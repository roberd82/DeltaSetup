namespace DeltaSetup.Core;

internal static class FsUtil
{
	// Linux paths are case-sensitive; Windows and (usually) macOS are not.
	public static StringComparer Comparer =>
		OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

	public static string Normalize(string path)
	{
		var result = path.Trim();

		if (!Path.IsPathRooted(result))
		{
			return result;
		}

		try
		{
			result = Path.GetFullPath(result);
		}
		catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
		{
			return result;
		}

		var root = Path.GetPathRoot(result) ?? "";
		var trimmed = result.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		return trimmed.Length < root.Length ? root : trimmed;
	}

	public static void AddUnique(List<string> paths, string path)
	{
		var normalized = Normalize(path);

		if (normalized.Length == 0)
		{
			return;
		}

		foreach (var existing in paths)
		{
			if (Comparer.Equals(existing, normalized))
			{
				return;
			}
		}

		paths.Add(normalized);
	}

	// A missing or unreadable file behaves like an empty one, as in the Inno script.
	public static string[] ReadLinesOrEmpty(string path)
	{
		try
		{
			return File.ReadAllLines(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return [];
		}
	}
	
	// Deletes a folder even when it contains read-only files, which would make a plain delete fail.
	public static void DeleteDirectory(string path) {
		foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)) {
			File.SetAttributes(file, FileAttributes.Normal);
		}

		Directory.Delete(path, recursive: true);
	}
}