namespace DeltaSetup.Core;

public sealed record PlatformInfo(
	string Id,                          // lookup key for the localized dropdown label
	string CliFlag,                     // extra CLI argument ("" = none)
	bool RequiresGamePath,              // installer should look for the game
	bool ForceBorders,                  // always pass --borders
	bool NeedsOutputPath,               // user picks an output folder
	IReadOnlyList<string> OverrideUrls  // .7z files merged into the scripts folder
);

public static class Platforms
{
	public static readonly PlatformInfo Windows = new PlatformInfo(
		"PlatformWindows", "", true, false, false, Array.Empty<string>());

	public static readonly PlatformInfo Android = new PlatformInfo(
		"PlatformAndroid", "--droid", false, true, true,
		["https://github.com/roberd82/DeltranslatePatch-Optional/releases/download/latest/deltaquick.7z"]);

	public static readonly PlatformInfo Mac = new PlatformInfo(
		"PlatformMac", "--mac", false, false, false, Array.Empty<string>());

	// Declared LAST on purpose: static fields initialize in textual order,
	// so moving this above the fields would fill it with nulls.
	public static readonly IReadOnlyList<PlatformInfo> All = [Windows, Android, Mac];
}