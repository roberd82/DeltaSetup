namespace DeltaSetup.Shared;

// This class describes what a game folder looks like, and how to find things in one.
public static class GameLayout {
    public const string GameName = "DELTARUNE";
    public const string LangFolderName = "lang";     // the translation's language files
    public const string VideoFolderName = "vid";     // in chapter folders
    public const string ChapterFolderPattern = "chapter?_*";
    public static string ExecutableName => GameName.ToUpperInvariant() + ".exe";

    // Possible data names
    public static IReadOnlyList<string> SourceDataNames { get; } =
        [.. GamePlatforms.Sources
            .Where(p => p is not GamePlatform.NotSet)
            .Select(platform => platform.DataName)
            .Distinct()];

    // Find the folder with the actual game data on mac and linux
    public static string ResolveGameFolder(string path) {
        var folder = Path.TrimEndingDirectorySeparator(path);

        if (Directory.Exists(Path.Join(folder, GameName.ToUpperInvariant() + ".app"))) {
            folder = Path.Join(folder, GameName.ToUpperInvariant() + ".app");
        }

        if (string.Equals(Path.GetExtension(folder), ".app", StringComparison.OrdinalIgnoreCase)) {
            return Path.Combine(folder, "Contents", "Resources");
        }
        
        if (File.Exists(Path.Join(folder, "assets", "game.unx"))) {
            return Path.Join(folder, "assets");
        }

        return folder;
    }
    
    public static bool HasDataFile(string folder, GamePlatform source, bool includeReplaced = false) {
        var path = Path.Combine(folder, source.DataName);
        return File.Exists(path) || (includeReplaced && File.Exists(path + PatcherFiles.ReplacedExtension));
    }

    public static bool HasMenuData(string folder, GamePlatform source, bool includeReplaced = false) =>
        HasDataFile(folder, source, includeReplaced);
    
    public static GamePlatform? DetectPlatform(string folder) {
        foreach (var platform in GamePlatforms.Sources) {
            if (!HasMenuData(folder, platform)) {
                continue;
            }

            if (!platform.IsConsole || HasFolderEndingWith(folder, platform.Suffix)) {
                return platform;
            }
        }

        return null;
    }

    // Find all the possible data files
    public static IReadOnlyList<int> FindParts(string folder, GamePlatform source, bool includeReplaced = false) {
        var parts = new SortedSet<int>();

        if (HasMenuData(folder, source, includeReplaced)) {
            parts.Add(GameParts.Menu);
        }

        try {
            foreach (var directory in Directory.EnumerateDirectories(folder, "chapter?" + source.Suffix)) {
                var digit = Path.GetFileName(directory)["chapter".Length];

                if (digit is >= '1' and <= '9' && HasDataFile(directory, source, includeReplaced)) {
                    parts.Add(digit - '0');
                }
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // unreadable folder: report what was found so far
        }

        return [.. parts];
    }

    public static string DataFilePath(string folder, GamePlatform source, int part) {
        var partFolder = GameParts.FolderName(part, source);

        return Path.Combine(folder, partFolder, source.DataName);
    }

    // Chapter folders in order
    public static IReadOnlyList<string> ChapterFolders(string gameFolder) {
        try {
            return [.. Directory.EnumerateDirectories(gameFolder, ChapterFolderPattern)
                .Order(StringComparer.Ordinal)];
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return [];   // the chapter folders are optional
        }
    }

    private static bool HasFolderEndingWith(string folder, string suffix) {
        try {
            return Directory.EnumerateDirectories(folder)
                .Any(directory => Path.GetFileName(directory)
                    .EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return false;
        }
    }
}
