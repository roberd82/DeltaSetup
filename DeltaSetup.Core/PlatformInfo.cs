namespace DeltaSetup.Core;

public enum GameSource {
	Windows,    // DELTARUNE.exe plus data.win
	Mac,        // DELTARUNE.app, its Contents/Resources folder, or a folder containing it (needs game.ios)
	AnyKnown    // any game build the patcher can detect by its data file
}

public sealed record PlatformInfo(
	string Id,                          // lookup key for the localized dropdown label
	string CliFlag,                     // extra CLI argument ("" = none)
	bool RequiresGamePath,              // installer should look for the game
	bool? ForceBorders,                 // null = user decides; true/false = locked checked/unchecked
	bool NeedsOutputPath,               // user picks an output folder
	GameSource Source,                  // what a valid game folder looks like
	IReadOnlyList<string> OverrideUrls  // .7z files merged into the scripts folder
) {
	// Android builds need apktool.jar (and Java) next to the patcher.
	public bool NeedsApktool => CliFlag == "--droid";
}

public static class Platforms {
	public static readonly PlatformInfo Windows = new(
		"PlatformWindows", "", true, null, false, GameSource.Windows, []);

	public static readonly PlatformInfo Android = new(
		"PlatformAndroid", "--droid", false, true, true, GameSource.AnyKnown,
		["https://github.com/roberd82/DeltranslatePatch-Optional/releases/download/latest/deltaquick.7z"]);

	public static readonly PlatformInfo Mac = new(
		"PlatformMac", "--mac", false, null, false, GameSource.Mac, []);

	// Static fields initialize in textual order,
	// so moving this above the fields would fill it with nulls.
	public static readonly IReadOnlyList<PlatformInfo> All = [Windows, Android, Mac];
}
