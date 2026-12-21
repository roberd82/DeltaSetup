using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public static class InstallPaths {
	public const string LangFolderName = "lang";
	// Where the language files go: the output folder when the platform has one,
	// otherwise the game folder, with the same .app and assets fixes as the patcher.
	public static string LangDestination(WizardState state) {
		var target = state.Platform.NeedsOutputPath ? state.OutputPath : state.GamePath;
		return GameLayout.ResolveGameFolder(target);
	}
}
