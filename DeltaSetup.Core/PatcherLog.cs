using System.Text;

namespace DeltaSetup.Core;

public sealed record PatcherLogInfo(string Path, string? FirstLine);

public static class PatcherLog {
	private const int MaxLineLength = 512;

	// A new name for every run, outside the workspace so that the log outlives it.
	public static string NewPath() =>
		Path.Join(Path.GetTempPath(), $"DeltaSetup-patcher-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");

	// Null when the patcher wrote no log.
	public static PatcherLogInfo? Read(string path) {
		return File.Exists(path) ? new PatcherLogInfo(path, ReadFirstLine(path)) : null;
	}

	private static string? ReadFirstLine(string path) {
		try {
			using var reader = new StreamReader(path, Encoding.UTF8);
			var line = reader.ReadLine()?.Trim();

			if (string.IsNullOrEmpty(line)) {
				return null;
			}

			return line.Length > MaxLineLength ? line[..MaxLineLength] + "…" : line;
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
			return null;
		}
	}
}
