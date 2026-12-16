namespace DeltaSetup.Core;

// DisplayName is the path relative to the game folder, for showing to the user.
public sealed record BackupFile(string BackupPath, string OriginalPath, string DisplayName);

public static class BackupManager {
    private const string Extension = ".bak";

    // Backups the patcher made earlier: <data file>.bak in the game folder and in its chapterN_* folders.
    public static IReadOnlyList<BackupFile> Find(WizardState state) {
        // Platforms with an output folder patch a temporary copy, so the game folder has no backups.
        if (state.Platform.NeedsOutputPath) {
            return [];
        }

        return Find(GameValidator.ResolveGameFolder(state.GamePath));
    }

    internal static IReadOnlyList<BackupFile> Find(string gameFolder) {
        var result = new List<BackupFile>();

        if (!Directory.Exists(gameFolder)) {
            return result;
        }

        var folders = new List<string> { gameFolder };

        try {
            folders.AddRange(Directory.EnumerateDirectories(gameFolder, "chapter?_*").Order(StringComparer.Ordinal));
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // the chapter folders are optional
        }

        foreach (var folder in folders) {
            foreach (var name in GameValidator.KnownDataFiles) {
                var backup = Path.Combine(folder, name + Extension);

                if (File.Exists(backup)) {
                    result.Add(new BackupFile(backup, Path.Combine(folder, name),
                                              Path.GetRelativePath(gameFolder, backup)));
                }
            }
        }

        return result;
    }

    // Puts every backup back over its original; the backups themselves stay where they are. Not cancellable
    // on purpose: each file is swapped in atomically, so an interruption never leaves a half-written game file.
    public static Task RestoreAsync(IReadOnlyList<BackupFile> backups, IProgress<double>? progress) {
        return Task.Run(() => {
            for (var i = 0; i < backups.Count; i++) {
                Restore(backups[i]);
                progress?.Report((i + 1) / (double)backups.Count);
            }
        });
    }

    private static void Restore(BackupFile backup) {
        var temp = backup.OriginalPath + ".restore";

        if (File.Exists(backup.OriginalPath)) {
            File.SetAttributes(backup.OriginalPath, FileAttributes.Normal);   // the patcher clears read-only too
        }

        File.Copy(backup.BackupPath, temp, overwrite: true);
        File.Move(temp, backup.OriginalPath, overwrite: true);
    }
}