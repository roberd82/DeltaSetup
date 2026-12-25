using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public sealed record PlatformInfo(
	GamePlatform Kind,                  // which platform; names, flags and file layout come from DeltaSetup.Shared
	bool NeedsOutputPath,               // user picks an output folder
	GamePlatform Source,                // what a valid game folder looks like
	IReadOnlyList<string> OverrideUrls  // .7z files merged into the scripts folder
) {
	// Android builds need apktool.jar (and Java) next to the patcher.
	public bool NeedsApktool => Kind == GamePlatform.Droid;
}

public static class Platforms {
	public static readonly PlatformInfo Windows = new(
		GamePlatform.Windows,
		false,
		GamePlatform.Windows,
		[]
	);

	// the installer's Android support is considered discounted
	// since DeltaQuick has a built-in "Mods" tab that serves Deltranslate
	public static readonly PlatformInfo Android = new(
		GamePlatform.Droid,
		true,
		GamePlatform.NotSet,
		[
			"https://github.com/roberd82/DeltranslatePatch-Optional/releases/download/latest/deltaquick.7z"
		]
	);

	public static readonly PlatformInfo Mac = new(
		GamePlatform.Mac,
		false,
		GamePlatform.Mac,
		[]
	);
	
	// Linux means an actual Linux build with game.unx data files,
	// not the Windows version running with wine/proton
	// (deltarune doesn't have a proper Linux build yet)
	public static readonly PlatformInfo Linux = new(
		GamePlatform.Linux,
		false,
		GamePlatform.Linux,
		[]
	);

	// Supported platforms by the installer, what shows up in the drop-down
	public static IReadOnlyList<PlatformInfo> EnabledPlatforms => [
		Windows,
		//Android,
		Mac,
		//Linux
	];
}
