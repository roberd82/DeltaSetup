namespace DeltaSetup.Core.Tests;

public class VdfReaderTests
{
    [Fact]
    public void ParsesKeyValue_AndUnescapesBackslashes()
    {
        var ok = VdfReader.TryParseLine("\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"", out string key, out string value);

        Assert.True(ok);
        Assert.Equal("path", key);
        Assert.Equal(@"D:\SteamLibrary", value);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("")]
    [InlineData("\t\"apps\"")]
    public void NonKeyValueLines_AreRejected(string line)
    {
        Assert.False(VdfReader.TryParseLine(line, out _, out _));
    }
}

public class GameLocatorTests : IDisposable
{
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tmp))
        {
            Directory.Delete(_tmp, true);
        }
    }

    private static void MakeFullGame(string dir)
    {
        Directory.CreateDirectory(Path.Combine(dir, "chapter5_windows"));
        File.WriteAllText(Path.Combine(dir, "DELTARUNE.exe"), "");
        File.WriteAllText(Path.Combine(dir, "chapter5_windows", "data.win"), "");
    }

    private static string VdfEscape(string path) => path.Replace("\\", "\\\\");

    [Fact]
    public void UsesInstallDirFromAppManifest()
    {
        var steam = Path.Combine(_tmp, "steam");
        var steamapps = Path.Combine(steam, "steamapps");
        var game = Path.Combine(steamapps, "common", "DELTARUNE_Custom");

        MakeFullGame(game);
        File.WriteAllText(Path.Combine(steamapps, "appmanifest_1671210.acf"),
            "\"AppState\"\n{\n\t\"appid\"\t\t\"1671210\"\n\t\"installdir\"\t\t\"DELTARUNE_Custom\"\n}\n");

        Assert.Equal(game, GameLocator.FindInSteamRoots(new[] { steam }));
    }

    [Fact]
    public void FindsGameInSecondLibraryListedInLibraryFolders()
    {
        string steam = Path.Combine(_tmp, "steam");
        string lib2 = Path.Combine(_tmp, "lib2");
        string game = Path.Combine(lib2, "steamapps", "common", "DELTARUNE");

        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        MakeFullGame(game);

        var vdf =
            "\"libraryfolders\"\n{\n" +
            "\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + VdfEscape(steam) + "\"\n\t}\n" +
            "\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + VdfEscape(lib2) + "\"\n" +
            "\t\t\"apps\"\n\t\t{\n\t\t\t\"1671210\"\t\t\"123456\"\n\t\t}\n\t}\n}\n";
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), vdf);

        Assert.Equal(game, GameLocator.FindInSteamRoots(new[] { steam }));
    }

    [Fact]
    public void IncompleteGameFolder_IsNotAccepted()
    {
        var steam = Path.Combine(_tmp, "steam");
        var game = Path.Combine(steam, "steamapps", "common", "DELTARUNE");

        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(game, "DELTARUNE.exe"), "");   // no chapter5 data.win

        Assert.Null(GameLocator.FindInSteamRoots(new[] { steam }));
    }
}