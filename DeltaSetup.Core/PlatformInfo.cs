using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public sealed record PlatformInfo(
	GamePlatform Kind,                  // which platform; names, flags and file layout come from DeltaSetup.Shared
	bool RequiresGamePath,              // installer should look for the game
	bool NeedsOutputPath,               // user picks an output folder
	GamePlatform Source,                // what a valid game folder looks like
	IReadOnlyList<string> OverrideUrls  // .7z files merged into the scripts folder
) {
	public string CliFlag => Kind.CliFlag;
	public bool? ForceBorders => Kind.AddBorders;

	// Android builds need apktool.jar (and Java) next to the patcher.
	public bool NeedsApktool => Kind == GamePlatform.Droid;
}

public static class Platforms {
	public static readonly PlatformInfo Windows = new(
		GamePlatform.Windows, true, false, GamePlatform.Windows, []);

	public static readonly PlatformInfo Android = new(
		GamePlatform.Droid, false,  true, GamePlatform.NotSet,
		["https://github.com/roberd82/DeltranslatePatch-Optional/releases/download/latest/deltaquick.7z"]);

	public static readonly PlatformInfo Mac = new(
		GamePlatform.Mac, false, false, GamePlatform.Mac, []);

	// A property, not a field: a field would have to stay below the three above (static fields initialize in textual order).
	public static IReadOnlyList<PlatformInfo> EnabledPlatforms => [Windows, Android, Mac];
}
