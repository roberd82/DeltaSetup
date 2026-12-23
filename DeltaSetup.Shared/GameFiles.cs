namespace DeltaSetup.Shared;

// DisplayName is the path relative to the game folder, for showing to the user.
public sealed record BackupFile(string BackupPath, string OriginalPath, string DisplayName);

// One data file that is being replaced. The new content is staged next to it, and while the files
// are swapped the original waits as "replaced", so a failure half way can be rolled back.
public sealed class PendingFile(string target) {
    public string Target { get; } = target;
    public string Staged => Target + PatcherFiles.StagedExtension;
    public string Old => Target + PatcherFiles.ReplacedExtension;
    internal bool OriginalMoved { get; set; }
    internal bool PatchedInPlace { get; set; }
}

// Things that go wrong while committing. Each program words them for its own user.
public enum GameFileProblem {
    ReadOnly,         // the read-only attribute could not be removed from the path
    CommitFailed,     // a file could not be swapped in; everything is about to be put back
    RollbackFailed,   // the path (the ".old" file) still holds an original
    BackupFailed      // the patch is in place, but the original of the path was not kept or removed
}

// Everything that changes the game's data files after they have been made.
public static class GameFiles {
    // Backups made earlier: <data file>.bak in the game folder and in its chapterN_* folders.
    public static IReadOnlyList<BackupFile> FindBackups(string gameFolder) {
        var result = new List<BackupFile>();

        if (!Directory.Exists(gameFolder)) {
            return result;
        }

        foreach (var target in DataFileCandidates(gameFolder)) {
            var backup = target + PatcherFiles.BackupExtension;

            if (File.Exists(backup)) {
                result.Add(new BackupFile(backup, target, Path.GetRelativePath(gameFolder, backup)));
            }
        }

        return result;
    }

    // Puts every backup back over its original; the backups themselves stay where they are. Not cancellable
    // on purpose: each file is swapped in atomically, so an interruption never leaves a half-written game file.
    public static void RestoreBackups(IReadOnlyList<BackupFile> backups, IProgress<double>? progress) {
        for (var i = 0; i < backups.Count; i++) {
            var temp = backups[i].OriginalPath + ".restore";

            FileUtil.TryClearReadOnly(backups[i].OriginalPath);
            File.Copy(backups[i].BackupPath, temp, overwrite: true);
            File.Move(temp, backups[i].OriginalPath, overwrite: true);
            progress?.Report((i + 1) / (double)backups.Count);
        }
    }

    // If a run died between "original moved away" and "new file moved in", the game has no data file at all.
    // The original is still there as ".old": put it back before anything else looks at the folder.
    public static void RecoverInterruptedRuns(string gameFolder, Action<string>? onRecovered = null) {
        foreach (var target in DataFileCandidates(gameFolder)) {
            var old = target + PatcherFiles.ReplacedExtension;

            if (File.Exists(old) && !File.Exists(target)) {
                File.Move(old, target);
                onRecovered?.Invoke(target);
            }
        }
    }

    // Swaps the staged files in. Either all of them end up in place or none does: when one step fails,
    // everything done so far is undone, and the exception goes on to the caller.
    public static void Commit(IReadOnlyList<PendingFile> files, bool makeBackups,
                              Action<GameFileProblem, string, Exception?>? report = null) {
        try {
            foreach (var file in files) {
                if (!FileUtil.TryClearReadOnly(file.Target)) {
                    report?.Invoke(GameFileProblem.ReadOnly, file.Target, null);
                }

                File.Move(file.Target, file.Old, overwrite: true);
                file.OriginalMoved = true;

                File.Move(file.Staged, file.Target);
                file.PatchedInPlace = true;
            }
        } catch (Exception ex) {
            report?.Invoke(GameFileProblem.CommitFailed, "", ex);
            RollBack(files, report);
            throw;
        }

        // Point of no return: the patch is in place. What is left only decides what happens to the originals.
        foreach (var file in files) {
            try {
                if (makeBackups) {
                    File.Move(file.Old, file.Target + PatcherFiles.BackupExtension, overwrite: true);
                } else {
                    File.Delete(file.Old);
                }
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                report?.Invoke(GameFileProblem.BackupFailed, file.Target, ex);
            }
        }
    }

    private static void RollBack(IReadOnlyList<PendingFile> files,
                                 Action<GameFileProblem, string, Exception?>? report) {
        for (var i = files.Count - 1; i >= 0; i--) {
            var file = files[i];

            if (!file.OriginalMoved) {
                continue;
            }

            try {
                if (file.PatchedInPlace && File.Exists(file.Target)) {
                    File.Delete(file.Target);
                }

                File.Move(file.Old, file.Target, overwrite: true);
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                // The original is still next to it as ".old", so nothing is lost.
                report?.Invoke(GameFileProblem.RollbackFailed, file.Old, ex);
            }
        }
    }

    // Every place a data file can be, whether it is there or not.
    private static IEnumerable<string> DataFileCandidates(string gameFolder) {
        List<string> folders = [gameFolder, .. GameLayout.ChapterFolders(gameFolder)];

        return folders.SelectMany(folder => GameLayout.SourceDataNames.Select(name => Path.Combine(folder, name)));
    }
}
