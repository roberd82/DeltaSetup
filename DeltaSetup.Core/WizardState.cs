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