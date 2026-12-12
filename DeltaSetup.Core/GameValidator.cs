namespace DeltaSetup.Core;

public static class GameValidator
{
	public const string ExecutableName = "DELTARUNE.exe";

	// Full game = the exe plus chapter 5's data file (same rule as CheckDeltaruneLoc).
	public static bool IsFullGameFolder(string? directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			return false;
		}

		return File.Exists(Path.Combine(directory, ExecutableName))
		       && File.Exists(Path.Combine(directory, "chapter5_windows", "data.win"));
	}
}