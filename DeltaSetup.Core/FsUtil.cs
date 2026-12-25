using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public static class FsUtil
{
	public static string Normalize(string path)
	{
		var result = ExpandHome(path.Trim());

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
	
	private static string ExpandHome(string path)
	{
		var isHome = path == "~" || path.StartsWith("~/", StringComparison.Ordinal)
		             || path.StartsWith("~" + Path.DirectorySeparatorChar, StringComparison.Ordinal);

		if (!isHome)
		{
			return path;
		}

		var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		return path.Length <= 2 ? home : Path.Join(home, path[2..]);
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
			if (FileUtil.PathComparer.Equals(existing, normalized))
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
}
