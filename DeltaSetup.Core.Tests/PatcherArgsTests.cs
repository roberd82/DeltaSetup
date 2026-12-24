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
    public void Android_ForcesBordersAndPassesOutputAndFlag()
    {
        var state = NewState();
        state.Platform = Platforms.Android;
        state.OutputPath = "/out";

        var args = PatcherArgs.Build(state, Scripts, ["/tmp/o0"]);

        Assert.Equal(new[]
        {
            "--game", Game, "--scripts", Scripts,
            "--output", "/out", "--droid",
            "--override", "/tmp/o0",
            "--borders"
        }, args);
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

    [Fact]
    public void Order_MatchesInnoScript()
    {
        var state = NewState();
        state.MakeBackups = true;
        state.UseBorders = true;
        Detect(state, 2);
        state.DeselectedParts.UnionWith([1, 2]);

        var args = PatcherArgs.Build(state, Scripts, ["/tmp/o0", "/tmp/o1"]);

        Assert.Equal(new[]
        {
            "--game", state.GamePath, "--scripts", Scripts,
            "--override", "/tmp/o0", "--override", "/tmp/o1",
            "--make-backups",
            "--files", "ch0",
            "--borders"
        }, args);
    }

    [Fact]
    public void NoChaptersSelected_Throws()
    {
        WizardState state = NewState();
        Detect(state, 1);
        state.DeselectedParts.UnionWith([0, 1]);

        Assert.Throws<InvalidOperationException>(
            () => PatcherArgs.Build(state, Scripts, Array.Empty<string>()));
    }
    
    [Fact]
    public void ForceBordersNull_LeavesItToTheUser()
    {
        var state = NewState();

        Assert.False(state.NeedsBorders);
        state.UseBorders = true;
        Assert.True(state.NeedsBorders);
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
