using System.ComponentModel;
using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public sealed class Installer(IInstallEnvironment environment, InstallSources? sources = null) {
    private readonly InstallSources _sources = sources ?? InstallSources.Default;

    // Cancelling throws OperationCanceledException; every other outcome is an InstallResult.
    public async Task<InstallResult> RunAsync(WizardState state, IProgress<InstallProgress>? progress,
                                              IProgress<string>? output, CancellationToken ct) {
        ct.ThrowIfCancellationRequested();

        if (state.DeselectedParts.Count > 0 && state.SelectedParts.Count == 0) {
            return InstallResult.Failed(InstallFailure.NoPartsSelected, null);
        }

        await Task.Run(() => TempFolders.SweepStale(TempFolders.InstallerPrefix), ct);
        using var workspace = Workspace.Create();

        try {
            // 0. Android needs apktool.jar next to the installer. It is never bundled or downloaded,
            //    so check for it before anything else happens.
            var apktool = Path.Combine(environment.OfflineFolder, PatcherFiles.ApktoolFileName);

            switch (state.Platform.NeedsApktool) {
                case true when !File.Exists(apktool):
                    return InstallResult.Failed(InstallFailure.ApktoolMissing, environment.OfflineFolder);
                case true when !await environment.IsJavaAvailableAsync(ct):
                    return InstallResult.Failed(InstallFailure.JavaMissing, null);
            }

            // 0b. Backups from an earlier run: ask now, but only restore once everything is fetched.
            var backups = await Task.Run(() => FindBackups(state), ct);
            var restoreChoice = backups.Count > 0
                ? await environment.ConfirmRestoreBackupsAsync(
                    [.. backups.Select(backup => backup.DisplayName)], state.MakeBackups)
                : RestoreChoice.Keep;

            if (restoreChoice == RestoreChoice.Cancel) {
                return InstallResult.Failed(InstallFailure.RestoreCancelled, null);
            }
            
            // 1. Fetch everything first, so a network problem leaves the game untouched.
            var lang = state.SkipLangFiles
                ? null
                : await AcquireAsync(OfflineKind.Lang, InstallItem.Lang, _sources.Lang, workspace, progress, ct);
            var scripts = await AcquireAsync(OfflineKind.Scripts, InstallItem.Scripts, _sources.Scripts, workspace, progress, ct);
            var borders = state.NeedsBorders
                ? await AcquireAsync(OfflineKind.Borders, InstallItem.Borders, _sources.Borders, workspace, progress, ct)
                : null;
            var overrides = await AcquireOverridesAsync(state.Platform, workspace, progress, ct);

            // 2. The patcher itself
            ct.ThrowIfCancellationRequested();
            string patcher;

            try {
                progress?.Report(new InstallProgress(InstallStep.Extracting, InstallItem.Patcher));
                patcher = await environment.PreparePatcherAsync(workspace, ct);
            } catch (Exception ex) when (ex is not OperationCanceledException) {
                return InstallResult.Failed(InstallFailure.PatcherMissing, Describe(ex));
            }

            if (state.Platform.NeedsApktool) {
                var target = Path.Combine(Path.GetDirectoryName(patcher)!, PatcherFiles.ApktoolFileName);
                await Task.Run(() => File.Copy(apktool, target, overwrite: true), ct);
            }
            
            // 2b. Put the original files back before anything is written to the game folder.
            if (restoreChoice == RestoreChoice.Restore) {
                ct.ThrowIfCancellationRequested();
                progress?.Report(new InstallProgress(InstallStep.Restoring, InstallItem.Backups));

                try {
                    var restored = new ProgressAdapter<double>(fraction =>
                        progress?.Report(new InstallProgress(InstallStep.Restoring, InstallItem.Backups, fraction)));
                    await Task.Run(() => GameFiles.RestoreBackups(backups, restored), CancellationToken.None);
                } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                    return InstallResult.Failed(InstallFailure.Restore, Describe(ex));
                }
            }

            // 3. Unpack. The language files go straight into the game (or output) folder.
            if (lang != null) {
                var destination = GameLayout.ResolveGameFolder(state.Platform.NeedsOutputPath && state.OutputPath != "" ? state.OutputPath : state.GamePath);

                // Replace an existing lang folder instead of merging into it, so files that
                // the new translation no longer has don't stay behind.
                var oldLang = Path.Combine(destination, GameLayout.LangFolderName);

                if (Directory.Exists(oldLang)) {
                    await Task.Run(() => FileUtil.DeleteDirectory(oldLang), ct);
                }

                await ExtractAsync(lang, destination, InstallItem.Lang, 0, 0, progress, ct);
            }

            await ExtractAsync(scripts, workspace.Scripts, InstallItem.Scripts, 0, 0, progress, ct);

            if (borders != null) {
                await ExtractAsync(borders, workspace.Borders, InstallItem.Borders, 0, 0, progress, ct);
            }

            var overrideDirs = new List<string>();

            for (var i = 0; i < overrides.Count; i++) {
                var dir = workspace.Override(i);
                await ExtractAsync(overrides[i], dir, InstallItem.Override, i + 1, overrides.Count, progress, ct);
                overrideDirs.Add(dir);
            }

            // 4. Patch
            ct.ThrowIfCancellationRequested();
            progress?.Report(new InstallProgress(InstallStep.Patching, InstallItem.None));
            var logPath = PatcherLog.NewPath();
            var args = PatcherArgs.Build(state, workspace.Scripts, overrideDirs, logPath);
            PatcherResult result;

            try {
                result = await PatcherRunner.RunAsync(patcher, args, output, ct);
            } catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException) {
                return InstallResult.Failed(InstallFailure.PatcherStart, Describe(ex));
            }

            if (result.Succeeded) {
                DeleteLog(logPath);
                return InstallResult.Success;
            }

            var log = PatcherLog.Read(logPath);
            return new InstallResult(InstallFailure.PatcherExit, log?.FirstLine, result.ExitCode, log?.Path);
        } catch (DownloadException ex) {
            return InstallResult.Failed(InstallFailure.Download, ex.InnerException?.Message) with {
                FileName = ex.FileName,
                DownloadIncomplete = ex.InnerException is IncompleteDownloadException
            };
        } catch (ExtractException ex) when (ex.InnerException is UnauthorizedAccessException
                                               or (IOException and not EndOfStreamException)) {
            // The disk's fault, not the archive's: this gets the locked and read-only hint.
            return InstallResult.Failed(InstallFailure.Files, ex.InnerException.Message) with { FileName = ex.FileName };
        } catch (ExtractException ex) {
            return InstallResult.Failed(InstallFailure.Extract, ex.InnerException?.Message) with { FileName = ex.FileName };
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return InstallResult.Failed(InstallFailure.Files, Describe(ex));
        }
    }

    private static void DeleteLog(string path) {
        try {
            File.Delete(path);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // only a leftover in the temp folder
        }
    }

    // Platforms with an output folder patch a temporary copy, so the game folder has no backups.
    private static IReadOnlyList<BackupFile> FindBackups(WizardState state) {
        return state.Platform.NeedsOutputPath
            ? []
            : GameFiles.FindBackups(GameLayout.ResolveGameFolder(state.GamePath));
    }

    // Offline file next to the installer (if the user accepts it), otherwise a download.
    private async Task<string> AcquireAsync(OfflineKind kind, InstallItem item, DownloadSource source,
                                            Workspace workspace, IProgress<InstallProgress>? progress,
                                            CancellationToken ct) {
        var offline = ArchiveFormats.FindFile(environment.OfflineFolder, Path.GetFileNameWithoutExtension(source.FileName));

        if (offline != null && await environment.UseOfflineAsync(kind, Path.GetFileName(offline))) {
            var copy = Path.Combine(workspace.Downloads, Path.GetFileName(offline));
            await Task.Run(() => File.Copy(offline, copy, overwrite: true), ct);
            return copy;
        }

        return await DownloadAsync(source, item, 0, 0, workspace, progress, ct);
    }

    private static Task<string> DownloadAsync(DownloadSource source, InstallItem item, int index, int count,
                                              Workspace workspace, IProgress<InstallProgress>? progress,
                                              CancellationToken ct) {
        var adapter = new ProgressAdapter<TransferProgress>(transfer => progress?.Report(new InstallProgress(
            InstallStep.Downloading, item,
            transfer.TotalBytes is > 0 ? (double)transfer.BytesReceived / transfer.TotalBytes.Value : null,
            index, count)));

        return Downloader.DownloadAsync(source, workspace.Downloads, adapter, ct);
    }

    // Offline override archives replace the platform's own downloads when the user accepts them.
    private async Task<List<string>> AcquireOverridesAsync(PlatformInfo platform, Workspace workspace,
                                                           IProgress<InstallProgress>? progress,
                                                           CancellationToken ct) {
        var result = new List<string>();
        var offline = FindOfflineOverrides(environment.OfflineFolder);

        if (offline.Count > 0 && await environment.UseOfflineAsync(OfflineKind.Overrides, "")) {
            foreach (var (index, path) in offline) {
                var copy = Path.Combine(workspace.Downloads, Path.GetFileName(path));
                await Task.Run(() => File.Copy(path, copy, overwrite: true), ct);
                result.Add(copy);
            }

            return result;
        }

        for (var i = 0; i < platform.OverrideUrls.Count; i++) {
            var source = Sources.Override(i, platform.OverrideUrls[i]);
            result.Add(await DownloadAsync(source, InstallItem.Override, i + 1, platform.OverrideUrls.Count,
                                           workspace, progress, ct));
        }

        return result;
    }

    // override_<n>.<archive> files next to the installer, in numeric order. If one number has several
    // formats the best-ranked wins. A lone override.<archive> counts as number 0.
    internal static IReadOnlyList<(int Index, string Path)> FindOfflineOverrides(string folder) {
        if (!Directory.Exists(folder)) {
            return [];
        }

        var best = new SortedDictionary<int, (int Rank, string Path)>();

        foreach (var path in Directory.EnumerateFiles(folder, "override_*")) {
            var name = Path.GetFileName(path);
            var extension = ArchiveFormats.GetExtension(name);

            if (extension == null || !int.TryParse(name["override_".Length..^extension.Length], out var index) || index < 0) {
                continue;
            }

            var rank = ArchiveFormats.Rank(extension);

            if (!best.TryGetValue(index, out var current) || rank < current.Rank) {
                best[index] = (rank, path);
            }
        }

        if (best.Count > 0) {
            return best.Select(pair => (pair.Key, pair.Value.Path)).ToList();
        }

        var single = ArchiveFormats.FindFile(folder, "override");
        return single == null ? [] : [(0, single)];
    }

    private static Task ExtractAsync(string archive, string destination, InstallItem item, int index, int count,
                                     IProgress<InstallProgress>? progress, CancellationToken ct) {
        var adapter = new ProgressAdapter<ExtractProgress>(extract => progress?.Report(new InstallProgress(
            InstallStep.Extracting, item,
            extract.Total > 0 ? (double)extract.Done / extract.Total : null,
            index, count)));

        return ArchiveExtractor.ExtractAsync(archive, destination, adapter, ct);
    }

    private static string Describe(Exception ex) {
        return ex.InnerException == null ? ex.Message : $"{ex.Message} ({ex.InnerException.Message})";
    }
}
