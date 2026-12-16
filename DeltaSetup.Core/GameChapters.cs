namespace DeltaSetup.Core;

public static class GameChapters {
    private static readonly string[] ConsoleSuffixes = ["_switch", "_ps4", "_ps5", "_xbox"];

    // Index 0 = menu, 1..5 = chapters: true when that part's data file exists in the game folder.
    public static bool[] Detect(PlatformInfo platform, string path) {
        var present = new bool[WizardState.ChapterCount];
        var folder = GameValidator.ResolveGameFolder(path);
        var source = FindSource(platform.Source, folder);

        if (source == null) {
            return present;
        }

        var (dataName, suffix) = source.Value;
        present[0] = File.Exists(Path.Combine(folder, dataName));

        for (var i = 1; i < present.Length; i++) {
            present[i] = File.Exists(Path.Combine(folder, $"chapter{i}{suffix}", dataName));
        }

        return present;
    }

    // The data file name and chapter-folder suffix of the game's own platform (as the patcher detects it).
    private static (string DataName, string Suffix)? FindSource(GameSource source, string folder) {
        switch (source) {
            case GameSource.Windows:
                return ("data.win", "_windows");
            case GameSource.Mac:
                return ("game.ios", "_mac");
        }

        if (File.Exists(Path.Combine(folder, "data.win"))) {
            return ("data.win", "_windows");
        }

        if (File.Exists(Path.Combine(folder, "game.ios"))) {
            return ("game.ios", "_mac");
        }

        if (File.Exists(Path.Combine(folder, "game.unx"))) {
            return ("game.unx", "_linux");
        }

        if (File.Exists(Path.Combine(folder, "game.win"))) {
            var suffix = ConsoleSuffixes.FirstOrDefault(candidate => HasFolderEndingWith(folder, candidate));
            return suffix == null ? null : ("game.win", suffix);
        }

        return null;
    }

    private static bool HasFolderEndingWith(string folder, string suffix) {
        try {
            return Directory.EnumerateDirectories(folder, "*" + suffix).Any();
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return false;
        }
    }
}