using System.Text;
using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public sealed record PatcherLogInfo(string Path, string? FirstLine);

public static class PatcherLog {
	public const string FileName = PatcherFiles.LogFileName;
	private const int MaxLineLength = 512;

	// Finds the log the patcher wrote for a failed run. The patcher writes it into the
	// game folder after its own .app/assets fixes, so the resolved folder is checked first.
	// Logs older than notBeforeUtc are ignored, so an old failure is never shown for a new one.
	public static PatcherLogInfo? Find(string gamePath, DateTime notBeforeUtc) {
		foreach (var folder in new[] { GameLayout.ResolveGameFolder(gamePath), gamePath }) {
			var path = Path.Combine(folder, FileName);

			if (File.Exists(path) && File.GetLastWriteTimeUtc(path) >= notBeforeUtc) {
				return new PatcherLogInfo(path, ReadFirstLine(path));
			}
		}

		return null;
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