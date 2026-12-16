namespace DeltaSetup.Core;

public static class GameValidator
{
	public const string ExecutableName = "DELTARUNE.exe";
	
	// Valid = the exe and the menu's data file. Which chapters exist is detected by GameChapters.
	public static bool IsWindowsGameFolder(string? directory) {
		if (string.IsNullOrWhiteSpace(directory)) {
			return false;
		}

		return File.Exists(Path.Combine(directory, ExecutableName))
		       && File.Exists(Path.Combine(directory, "data.win"));
	}
	
	internal static readonly string[] KnownDataFiles = ["data.win", "game.ios", "game.unx", "game.win"];

	// The check the page should use: it knows what each platform's folder looks like.
	public static bool IsValidGameFolder(PlatformInfo platform, string? path) {
		if (string.IsNullOrWhiteSpace(path)) {
			return false;
		}

		return platform.Source switch {
			GameSource.Windows => IsWindowsGameFolder(path),
			GameSource.Mac => IsMacGameFolder(path),
			GameSource.AnyKnown => IsKnownGameFolder(path),
			_ => false
		};
	}

	// Mirrors the "fix Mac paths" step the patcher applies to --game.
	public static string ResolveGameFolder(string path) {
		var folder = path;

		if (Directory.Exists(Path.Join(folder, "DELTARUNE.app"))) {
			folder = Path.Join(folder, "DELTARUNE.app");
		}

		if (string.Equals(Path.GetExtension(folder), ".app", StringComparison.OrdinalIgnoreCase)) {
			return Path.Combine(folder, "Contents", "Resources");
		}

		if (File.Exists(Path.Join(folder, "assets", "game.unx"))) {
			return Path.Join(folder, "assets");
		}

		return folder;
	}

	private static bool IsMacGameFolder(string path) {
		return File.Exists(Path.Combine(ResolveGameFolder(path), "game.ios"));
	}

	private static bool IsKnownGameFolder(string path) {
		var folder = ResolveGameFolder(path);

		return KnownDataFiles.Any(name => File.Exists(Path.Combine(folder, name)));
	}
}