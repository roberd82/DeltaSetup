using DeltaSetup.Shared;

namespace DeltaSetup.Core;

// Parts are numbered 0 = the menu, N = chapter N. There is no fixed number of chapters:
// the game folder decides which parts exist.
public sealed class WizardState {
	public PlatformInfo Platform { get; set; } =
		OperatingSystem.IsMacOS() && Platforms.EnabledPlatforms.Contains(Platforms.Mac)
			? Platforms.Mac
			: OperatingSystem.IsLinux() && Platforms.EnabledPlatforms.Contains(Platforms.Linux)
				? Platforms.Linux
				: Platforms.Windows;
	public string GamePath { get; set; } = "";
	public string OutputPath { get; set; } = "";
	public bool MakeBackups { get; set; }
	public bool SkipLangFiles { get; set; }
	public bool UseBorders { get; set; }

	// Parts found in the game folder (detected when the Advanced dialog opens; empty until then).
	public IReadOnlyList<int> PresentParts { get; private set; } = [];

	// Parts the user unticked in the Advanced dialog. Empty means "patch everything".
	public HashSet<int> DeselectedParts { get; } = [];

	// The parts to patch. Only meaningful once PresentParts has been detected.
	public IReadOnlyList<int> SelectedParts => [.. PresentParts.Where(part => !DeselectedParts.Contains(part))];

	public bool NeedsBorders => Platform.Kind.AddBorders ?? UseBorders;

	private string? _selectionPath;

	// Call with every valid game folder the user ends up with (never with invalid ones). A different folder
	// resets the selection to "everything"; the same folder as last time keeps it.
	public void SetValidGamePath(string path) {
		var normalized = Path.TrimEndingDirectorySeparator(path);

		if (_selectionPath != null && FileUtil.PathComparer.Equals(normalized, _selectionPath)) {
			return;
		}

		_selectionPath = normalized;
		DeselectedParts.Clear();
		PresentParts = [];
	}

	// Stores a fresh detection and removes de-selections of parts that aren't in the folder.
	public void DetectPresentChapters() {
		var folder = GameLayout.ResolveGameFolder(GamePath);
		if (Platform.Source is not GamePlatform.NotSet) {
			PresentParts = GameLayout.FindParts(folder, Platform.Source, includeReplaced: true);
		} else {
			var detectedPlatform = GameLayout.DetectPlatform(folder);
			if (detectedPlatform is null)
				throw new FileNotFoundException($"No valid game files found at {folder}");
			PresentParts = GameLayout.FindParts(folder, detectedPlatform.Value);
		}
		DeselectedParts.IntersectWith(PresentParts);
	}
}
