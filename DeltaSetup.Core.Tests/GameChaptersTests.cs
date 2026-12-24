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
}
