namespace DeltaSetup.Core.Tests;

public class PatcherArgsTests
{
    private const string Game = "/games/DELTARUNE";
    private const string Scripts = "/tmp/scripts";

    private static WizardState NewState()
    {
        return new WizardState {
            Platform = Platforms.Windows,
            GamePath = Game
        };
    }

    [Fact]
    public void Windows_Defaults_OnlyGameAndScripts()
    {
        var args = PatcherArgs.Build(NewState(), Scripts, []);

        Assert.Equal(new[] { "--game", Game, "--scripts", Scripts }, args);
    }

    [Fact]
    public void DeselectedChapters_ProduceFilesList()
    {
        var state = NewState();
        Detect(state, 5);
        state.DeselectedParts.UnionWith([1, 3]);

        var args = PatcherArgs.Build(state, Scripts, []);

        Assert.Equal(new[]
        {
            "--game", state.GamePath, "--scripts", Scripts,
            "--files", "ch0,ch2,ch4,ch5"
        }, args);
    }

    // Fills PresentParts with the menu and chapters 1..lastChapter.
    private static void Detect(WizardState state, int lastChapter)
    {
        var game = Directory.CreateTempSubdirectory("deltasetup-").FullName;
        File.WriteAllText(Path.Combine(game, "data.win"), "");

        for (var i = 1; i <= lastChapter; i++)
        {
            var chapter = Directory.CreateDirectory(Path.Combine(game, $"chapter{i}_windows"));
            File.WriteAllText(Path.Combine(chapter.FullName, "data.win"), "");
        }

        state.GamePath = game;
        state.DetectPresentChapters();
        Directory.Delete(game, true);
    }
}
