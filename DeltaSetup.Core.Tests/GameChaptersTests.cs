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

        Assert.Equal([0, 1, 3], GameChapters.Detect(Platforms.Windows, _tmp));
    }

    [Fact]
    public void Android_DetectsTheSourcePlatformFromTheMenuFile() {
        Touch("game.ios");
        Touch("chapter2_mac", "game.ios");

        Assert.Equal([0, 2], GameChapters.Detect(Platforms.Android, _tmp));
    }

    [Fact]
    public void NoMenuFile_MeansNothingIsPresent() {
        Touch("chapter1_windows", "data.win");

        Assert.Empty(GameChapters.Detect(Platforms.Android, _tmp));
    }

    [Fact]
    public void Windows_FindsChaptersBeyondFive() {
        Touch("chapter6_windows", "data.win");

        Assert.Equal([6], GameChapters.Detect(Platforms.Windows, _tmp));
    }
    
    [Fact]
    public void SetPresentParts_DropsDeselectionsOfMissingParts_AndKeepsTheRest() {
        var state = new WizardState();
        state.DeselectedParts.UnionWith([1, 4]);

        state.SetPresentParts([0, 1, 2]);

        Assert.Equal([0, 1, 2], state.PresentParts);
        Assert.Equal([1], state.DeselectedParts.Order());
        Assert.Equal([0, 2], state.SelectedParts);
    }

    [Fact]
    public void SetValidGamePath_ResetsOnANewFolder_AndKeepsTheSelectionOnTheSameOne() {
        var state = new WizardState();
        state.SetValidGamePath("/games/a");
        state.DeselectedParts.Add(2);

        state.SetValidGamePath("/games/a/");   // same folder, trailing separator
        Assert.Contains(2, state.DeselectedParts);

        state.SetValidGamePath("/games/b");    // a different valid folder
        Assert.Empty(state.DeselectedParts);

        state.DeselectedParts.Add(2);
        state.SetValidGamePath("/games/a");    // not the last valid folder any more
        Assert.Empty(state.DeselectedParts);
    }
}