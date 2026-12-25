using DeltaSetup.Shared;

namespace DeltaSetup.Core.Tests;

// Swapping, rolling back and recovering the game's data files, which the patcher does.
public sealed class GameFilesTests : IDisposable {
    private readonly string _game = Directory.CreateTempSubdirectory("deltasetup-").FullName;

    public void Dispose() => Directory.Delete(_game, true);

    private PendingFile Pending(string name) {
        var file = new PendingFile(Path.Combine(_game, name));
        File.WriteAllText(file.Target, "original");
        File.WriteAllText(file.Staged, "patched");
        return file;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Commit_PutsThePatchedFileInPlace_AndKeepsTheOriginalOnlyOnRequest(bool makeBackups) {
        var file = Pending("data.win");

        GameFiles.Commit([file], makeBackups);

        var backup = file.Target + PatcherFiles.BackupExtension;
        Assert.Equal("patched", File.ReadAllText(file.Target));
        Assert.Equal(makeBackups, File.Exists(backup));
        Assert.False(File.Exists(file.Old));
    }

    [Fact]
    public void Commit_PutsEveryOriginalBack_WhenOneFileFails() {
        var first = Pending("data.win");
        var second = Pending("other.win");
        File.Delete(second.Staged);     // so the second swap fails half way

        Assert.Throws<FileNotFoundException>(() => GameFiles.Commit([first, second], makeBackups: false));

        Assert.Equal("original", File.ReadAllText(first.Target));
        Assert.Equal("original", File.ReadAllText(second.Target));
    }

    [Fact]
    public void Recover_BringsBackAnOriginalThatWasMovedAway() {
        var target = Path.Combine(_game, "data.win");
        File.WriteAllText(target + PatcherFiles.ReplacedExtension, "original");

        GameFiles.RecoverInterruptedRuns(_game);

        Assert.Equal("original", File.ReadAllText(target));
    }

    [Fact]
    public void Validation_AcceptsAMenuDataFileLeftAsOld() {
        File.WriteAllText(Path.Combine(_game, GameLayout.ExecutableName), "");
        File.WriteAllText(Path.Combine(_game, "data.win" + PatcherFiles.ReplacedExtension), "original");

        Assert.True(GameValidator.IsWindowsGameFolder(_game));
        Assert.Equal([0], GameLayout.FindParts(_game, GamePlatform.Windows, includeReplaced: true));
        Assert.Empty(GameLayout.FindParts(_game, GamePlatform.Windows));
    }

    [Fact]
    public void FindBackups_IgnoresUnrelatedBakFiles() {
        File.WriteAllText(Path.Combine(_game, "notes.txt.bak"), "x");
        File.WriteAllText(Path.Combine(_game, "data.win.bak"), "x");

        var found = GameFiles.FindBackups(_game);

        Assert.Equal(["data.win.bak"], found.Select(backup => backup.DisplayName));
    }

    // The sweep deletes folders in the shared temp folder, so it has to be picky.
    [Fact]
    public void Sweep_DeletesOnlyOldFoldersNamedLikeARun() {
        const string prefix = "DeltaSetupTest-";
        var oldRun = TempFolders.NewPath(prefix);
        var newRun = TempFolders.NewPath(prefix);
        var lookalike = Path.Combine(Path.GetTempPath(), prefix + "my-files-" + Guid.NewGuid().ToString("N"));

        foreach (var folder in new[] { oldRun, newRun, lookalike }) {
            Directory.CreateDirectory(folder);
        }

        Directory.SetLastWriteTimeUtc(oldRun, DateTime.UtcNow.AddDays(-2));
        Directory.SetLastWriteTimeUtc(lookalike, DateTime.UtcNow.AddDays(-2));

        try {
            TempFolders.SweepStale(prefix);

            Assert.False(Directory.Exists(oldRun));
            Assert.True(Directory.Exists(newRun));
            Assert.True(Directory.Exists(lookalike));
        } finally {
            foreach (var folder in new[] { oldRun, newRun, lookalike }) {
                if (Directory.Exists(folder)) {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
