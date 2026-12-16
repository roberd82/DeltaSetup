namespace DeltaSetup.Core;

public sealed class WizardState
{
	// ch0 = menu, ch1..ch5 = chapters. Raise this to support more chapters.
	public const int ChapterCount = 6;

	public PlatformInfo Platform { get; set; } = Platforms.Windows;
	public string GamePath { get; set; } = "";
	public string OutputPath { get; set; } = "";
	public bool MakeBackups { get; set; }
	public bool SkipLangFiles { get; set; }
	public bool UseBorders { get; set; }
	
	// true = the game folder has this part (detected when the Advanced dialog opens)
	public bool[] ChapterPresent { get; } = new bool[ChapterCount];

	private string? _selectionPath;

	// Call with every valid game folder the user ends up with (never with invalid ones). A different folder
	// resets the selection to "everything"; the same folder as last time keeps it.
	public void SetValidGamePath(string path)
	{
		var normalized = Path.TrimEndingDirectorySeparator(path);

		if (_selectionPath != null && FsUtil.Comparer.Equals(normalized, _selectionPath))
		{
			return;
		}

		_selectionPath = normalized;
		Array.Fill(ChapterSelected, true);
		Array.Clear(ChapterPresent);
	}

	// Stores a fresh detection and drops chapters that aren't in the folder from the selection.
	public void SetPresentChapters(bool[] present)
	{
		Array.Copy(present, ChapterPresent, ChapterCount);

		for (var i = 0; i < ChapterCount; i++)
		{
			ChapterSelected[i] &= present[i];
		}
	}

	// true = selected for patching (Inno stored this inverted)
	public bool[] ChapterSelected { get; } = CreateAllSelected();

	public bool NeedsBorders => Platform.ForceBorders ?? UseBorders;

	private static bool[] CreateAllSelected()
	{
		var result = new bool[ChapterCount];
		Array.Fill(result, true);
		return result;
	}
}