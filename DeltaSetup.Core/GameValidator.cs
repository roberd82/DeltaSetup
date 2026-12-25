using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public static class GameValidator {
    // Valid = the exe and the menu's data file. Which chapters exist is detected by GameChapters.
    public static bool IsWindowsGameFolder(string? directory) {
        if (string.IsNullOrWhiteSpace(directory)) {
            return false;
        }

        return File.Exists(Path.Combine(directory, GameLayout.ExecutableName))
               && GameLayout.HasMenuData(directory, GamePlatform.Windows, includeReplaced: true);
    }

    // The check the page should use: it knows what each platform's folder looks like.
    public static bool IsValidGameFolder(PlatformInfo platform, string? path) {
        if (path == null || !Path.IsPathFullyQualified(path)) {
            return false;
        }

        return platform.Source switch {
            GamePlatform.Windows => IsWindowsGameFolder(path),
            GamePlatform.Mac => GameLayout.HasMenuData(GameLayout.ResolveGameFolder(path), GamePlatform.Mac, includeReplaced: true),
            GamePlatform.NotSet => GameLayout.DetectPlatform(GameLayout.ResolveGameFolder(path)) is not null,
            _ => false
        };
    }
}
