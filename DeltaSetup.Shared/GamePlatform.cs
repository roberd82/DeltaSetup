using System.Collections.ObjectModel;

namespace DeltaSetup.Shared;

// Every platform the patcher knows about. Droid is only ever a target: a game folder is never "Droid".
public enum GamePlatform {
    NotSet,     // only use as a temporary value before properly detectiong a platform
    Windows,
    Mac,
    Linux,
    Droid,
    Switch,
    Ps4,
    Ps5,
    Xbox
}

public static class GamePlatforms {
    // List of platforms that can be source platforms
    public static readonly IReadOnlyList<GamePlatform> Sources = [
        GamePlatform.Windows, GamePlatform.Mac, GamePlatform.Linux,
        GamePlatform.Switch, GamePlatform.Ps4, GamePlatform.Ps5, GamePlatform.Xbox
    ];

    // Every accepted platform flag. No flag means Windows
    public static readonly ReadOnlyDictionary<string, GamePlatform> Flags = new Dictionary<string, GamePlatform> {
        { "--mac", GamePlatform.Mac }, { "--macos", GamePlatform.Mac }, { "--macosx", GamePlatform.Mac }, { "--osx", GamePlatform.Mac },
        { "--linux", GamePlatform.Linux},
        { "--droid", GamePlatform.Droid}, { "--android", GamePlatform.Droid},
        { "--quick", GamePlatform.Droid}, { "--deltaquick", GamePlatform.Droid}, { "--quicktale", GamePlatform.Droid},
        { "--switch", GamePlatform.Switch}, { "--switch2", GamePlatform.Switch},
        { "--ps4", GamePlatform.Ps4},
        { "--ps5", GamePlatform.Ps5 },
        { "--xbox", GamePlatform.Xbox }
    }.AsReadOnly();
    
    private static readonly ReadOnlyDictionary<GamePlatform, string> DataNames = new Dictionary<GamePlatform, string> {
        { GamePlatform.Windows, "data.win" },
        { GamePlatform.Mac, "game.ios" },
        { GamePlatform.Linux, "game.unx" },
        { GamePlatform.Droid, "game.droid" },
        { GamePlatform.Switch, "game.win" },
        { GamePlatform.Ps4, "game.win" },
        { GamePlatform.Ps5, "game.win" },
        { GamePlatform.Xbox, "game.win" }
    }.AsReadOnly();
    
    private static readonly ReadOnlyDictionary<GamePlatform, string> Suffixes = new Dictionary<GamePlatform, string> {
        { GamePlatform.Windows, "_windows" },
        { GamePlatform.Mac, "_mac" },
        { GamePlatform.Linux, "_linux" },
        { GamePlatform.Droid, "_windows" },
        { GamePlatform.Switch, "_switch" },
        { GamePlatform.Ps4, "_ps4" },
        { GamePlatform.Ps5, "_ps5" },
        { GamePlatform.Xbox, "_xbox" }
    }.AsReadOnly();

    extension(GamePlatform platform) {
        public bool IsConsole => platform.DataName is "game.win";
        public bool? AddBorders {
            get {
                // Always force borders
                if (platform is GamePlatform.Droid) return true;

                // Don't add borders to platforms that already have them
                if (platform.IsConsole) return false;

                // null means the user can decide if they want borders or not
                return null;
            }
        }
        
        public string DataName =>
            DataNames.TryGetValue(platform, out var result)
            ? result
            : throw new InvalidOperationException("No DataName associated with platform!");

        public string Suffix => Suffixes.TryGetValue(platform, out var result) 
            ? result
            : throw new InvalidOperationException("No directory suffix associated with platform!");

        public string CliFlag =>
            platform != GamePlatform.Windows
                ? Flags.First(entry => entry.Value == platform).Key
                : "";
    }
}
