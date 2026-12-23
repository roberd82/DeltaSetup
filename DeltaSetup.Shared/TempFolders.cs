namespace DeltaSetup.Shared;

// The per-run temporary folders of both programs: <prefix><32 hex digits> in the temp folder.
public static class TempFolders {
    public const string InstallerPrefix = "DeltaSetup-";
    public const string PatcherPrefix = "DeltaPatcher-";

    private static readonly TimeSpan StaleAge = TimeSpan.FromHours(24);

    public static string NewPath(string prefix) =>
        Path.Join(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));

    // Folders of runs that were killed (a cancel, a crash, a power cut) are never cleaned by their
    // owner. This removes those older than a day. legacyName is a fixed folder older versions used.
    public static void SweepStale(string prefix, string? legacyName = null) {
        try {
            var cutoff = DateTime.UtcNow - StaleAge;

            foreach (var directory in Directory.EnumerateDirectories(Path.GetTempPath(), prefix.TrimEnd('-') + "*")) {
                var name = Path.GetFileName(directory);

                // Exact names only: somebody may well have unpacked "DeltaSetup-something" in there.
                var isRunFolder = name.StartsWith(prefix, StringComparison.Ordinal)
                                  && Guid.TryParseExact(name[prefix.Length..], "N", out _);

                if ((!isRunFolder && name != legacyName) || Directory.GetLastWriteTimeUtc(directory) >= cutoff) {
                    continue;
                }

                try {
                    FileUtil.DeleteDirectory(directory);
                } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                    // try the next one
                }
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // the sweep is a courtesy
        }
    }
}
