namespace DeltaSetup.Core;

public sealed record SteamLibraries(IReadOnlyList<string> All, IReadOnlyList<string> WithApp);

public static class SteamLibraryReader
{
	// Reads <steamRoot>/steamapps/libraryfolders.vdf.
	// All     = every library folder found (the root itself is always first).
	// WithApp = libraries whose entry lists the given app ID.
	public static SteamLibraries Read(string steamRoot, string appId)
	{
		var all = new List<string>();
		var withApp = new List<string>();
		FsUtil.AddUnique(all, steamRoot);

		var vdfPath = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
		var current = "";

		foreach (var line in FsUtil.ReadLinesOrEmpty(vdfPath))
		{
			if (!VdfReader.TryParseLine(line, out string key, out string value))
			{
				continue;
			}

			if (key.Equals("path", StringComparison.OrdinalIgnoreCase))
			{
				current = FsUtil.Normalize(value);
				FsUtil.AddUnique(all, current);
			}
			else if (key.Equals(appId, StringComparison.OrdinalIgnoreCase) && current.Length > 0)
			{
				FsUtil.AddUnique(withApp, current);
			}
			else
			{
				// Older format: "1"  "D:\\SteamLibrary"
				var candidate = FsUtil.Normalize(value);
				if (Path.IsPathRooted(candidate)
				    && Directory.Exists(Path.Combine(candidate, "steamapps")))
				{
					FsUtil.AddUnique(all, candidate);
				}
			}
		}

		return new SteamLibraries(all, withApp);
	}
}