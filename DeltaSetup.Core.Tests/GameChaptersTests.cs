namespace DeltaSetup.Core.Tests;

public class GameChaptersTests : IDisposable {
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

    public GameChaptersTests() {
        Directory.CreateDirectory(_tmp);
    }

    public void Dispose() {
        Directory.Delete(_tmp, true);
    }

    private void Touch(params string[] relative) {
        var path = Path.Combine(_tmp, Path.Combine(relative));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    [Fact]
    public void Windows_FindsMenuAndOnlyChaptersWithDataFiles() {
        Touch("data.win");
        Touch("chapter1_windows", "data.win");
        Touch("chapter3_windows", "data.win");
        Directory.CreateDirectory(Path.Combine(_tmp, "chapter2_windows"));   // folder without a data file

        Assert.Equal([true, true, false, true, false, false], GameChapters.Detect(Platforms.Windows, _tmp));
    }

    [Fact]
    public void Android_DetectsTheSourcePlatformFromTheMenuFile() {
        Touch("game.ios");
        Touch("chapter2_mac", "game.ios");

        Assert.Equal([true, false, true, false, false, false], GameChapters.Detect(Platforms.Android, _tmp));
    }

    [Fact]
    public void NoMenuFile_MeansNothingIsPresent() {
        Touch("chapter1_windows", "data.win");

        Assert.All(GameChapters.Detect(Platforms.Android, _tmp), present => Assert.False(present));
    }

    [Fact]
    public void SetPresentChapters_DropsMissingChaptersFromTheSelection_AndKeepsDeselectedOnes() {
        var state = new WizardState();
        state.ChapterSelected[1] = false;

        state.SetPresentChapters([true, true, true, false, false, false]);

        Assert.Equal([true, false, true, false, false, false], state.ChapterSelected);
        Assert.Equal([true, true, true, false, false, false], state.ChapterPresent);
    }

    [Fact]
    public void SetValidGamePath_ResetsOnANewFolder_AndKeepsTheSelectionOnTheSameOne() {
        var state = new WizardState();
        state.SetValidGamePath("/games/a");
        state.ChapterSelected[2] = false;

        state.SetValidGamePath("/games/a/");   // same folder, trailing separator
        Assert.False(state.ChapterSelected[2]);

        state.SetValidGamePath("/games/b");    // a different valid folder
        Assert.True(state.ChapterSelected[2]);

        state.ChapterSelected[2] = false;
        state.SetValidGamePath("/games/a");    // not the last valid folder any more
        Assert.True(state.ChapterSelected[2]);
    }
}