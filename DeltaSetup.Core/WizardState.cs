namespace DeltaSetup.Core;

// Parts are numbered 0 = the menu, N = chapter N. There is no fixed number of chapters:
// the game folder decides which parts exist.
public sealed class WizardState {
	public PlatformInfo Platform { get; set; } = Platforms.Windows;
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

	public bool NeedsBorders => Platform.ForceBorders ?? UseBorders;

	private string? _selectionPath;

	// Call with every valid game folder the user ends up with (never with invalid ones). A different folder
	// resets the selection to "everything"; the same folder as last time keeps it.
	public void SetValidGamePath(string path) {
		var normalized = Path.TrimEndingDirectorySeparator(path);

		if (_selectionPath != null && FsUtil.Comparer.Equals(normalized, _selectionPath)) {
			return;
		}

		_selectionPath = normalized;
		DeselectedParts.Clear();
		PresentParts = [];
	}

	// Stores a fresh detection and forgets deselections of parts that aren't in the folder.
	public void SetPresentParts(IReadOnlyList<int> present) {
		PresentParts = present;
		DeselectedParts.IntersectWith(present);
	}
}