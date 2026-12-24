using DeltaSetup.Shared;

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

        Assert.Equal([0, 1, 3], GameLayout.FindParts(_tmp, GamePlatform.Windows));
    }

    [Fact]
    public void Android_DetectsTheSourcePlatformFromTheMenuFile() {
        Touch("game.ios");
        Touch("chapter2_mac", "game.ios");

        var state = new WizardState { Platform = Platforms.Android, GamePath = _tmp };
        state.DetectPresentChapters();

        Assert.Equal([0, 2], state.PresentParts);
    }

    [Fact]
    public void NoMenuFile_MeansNothingIsPresent() {
        Touch("chapter1_windows", "data.win");

        var state = new WizardState { Platform = Platforms.Android, GamePath = _tmp };

        Assert.Throws<FileNotFoundException>(state.DetectPresentChapters);
    }

    [Fact]
    public void Windows_FindsChaptersBeyondFive() {
        Touch("chapter6_windows", "data.win");

        Assert.Equal([6], GameLayout.FindParts(_tmp, GamePlatform.Windows));
    }
    
    [Fact]
    public void Detect_DropsDeselectionsOfMissingParts_AndKeepsTheRest() {
        Touch("data.win");
        Touch("chapter1_windows", "data.win");
        Touch("chapter2_windows", "data.win");
        var state = new WizardState { Platform = Platforms.Windows, GamePath = _tmp };
        state.DeselectedParts.UnionWith([1, 4]);

        state.DetectPresentChapters();

        Assert.Equal([0, 1, 2], state.PresentParts);
        Assert.Equal([1], state.DeselectedParts.Order());
        Assert.Equal([0, 2], state.SelectedParts);
    }

    [Fact]
    public void SetValidGamePath_ResetsOnANewFolder_AndKeepsTheSelectionOnTheSameOne() {
        var state = new WizardState { Platform = Platforms.Windows };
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