namespace DeltaSetup.Core;

public static class GameChapters {
    private static readonly string[] ConsoleSuffixes = ["_switch", "_ps4", "_ps5", "_xbox"];

    private const string ChapterPrefix = "chapter";

    // The parts (0 = menu, N = chapter N) whose data file exists in the game folder, in ascending order.
    public static IReadOnlyList<int> Detect(PlatformInfo platform, string path) {
        var folder = GameValidator.ResolveGameFolder(path);
        var source = FindSource(platform.Source, folder);

        if (source == null) {
            return [];
        }

        var (dataName, suffix) = source.Value;
        var present = new List<int>();

        if (File.Exists(Path.Combine(folder, dataName))) {
            present.Add(0);
        }

        try {
            // Same discovery rule as the patcher: chapter<digit><suffix>.
            foreach (var directory in Directory.EnumerateDirectories(folder, ChapterPrefix + "?" + suffix)) {
                var digit = Path.GetFileName(directory)[ChapterPrefix.Length];

                if (digit is >= '1' and <= '9' && File.Exists(Path.Combine(directory, dataName))) {
                    present.Add(digit - '0');
                }
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // unreadable folder: report what was found so far
        }

        present.Sort();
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