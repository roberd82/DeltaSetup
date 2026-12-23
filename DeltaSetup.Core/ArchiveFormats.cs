namespace DeltaSetup.Core;

public static class ArchiveFormats {
	// Must stay above Extensions: static fields initialize in textual order.
	// Every tar compression SharpCompress can read, with the usual short names.
	private static readonly string[] TarExtensions = [
		".tar",
		".tar.bz2", ".tb2", ".tbz", ".tbz2", ".tz2",
		".tar.gz", ".taz", ".tgz",
		".tar.lz",
		".tar.xz", ".txz",
		".tar.Z", ".tZ", ".taZ",
		".tar.zst", ".tar.zstd", ".tzst", ".tzstd"
	];

	// Everything the installer can read, in priority order: 7z, then zip, then the rest alphabetically.
	public static IReadOnlyList<string> Extensions { get; } =
		[".7z", ".zip", .. TarExtensions.Concat([".rar", ".zipx"]).Order(StringComparer.Ordinal)];

	// "x.tar.gz" -> ".tar.gz"; null if the name isn't a supported archive.
	public static string? GetExtension(string fileName) {
		return Extensions.FirstOrDefault(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
	}

	// Lower is better: 0 for .7z, 1 for .zip, and so on.
	public static int Rank(string extension) {
		return Extensions.ToList().FindIndex(ext => ext.Equals(extension, StringComparison.OrdinalIgnoreCase));
	}

	public static bool IsTar(string fileName) {
		var extension = GetExtension(fileName);
		return extension != null && TarExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
	}

	// <folder>/<baseName> plus the best-ranked extension that exists, or null.
	public static string? FindFile(string folder, string baseName) {
		if (!Directory.Exists(folder)) {
			return null;
		}

		return Extensions
			.Select(extension => Path.Combine(folder, baseName + extension))
			.FirstOrDefault(File.Exists);
	}
}
