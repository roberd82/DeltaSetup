using System.IO.Compression;

namespace DeltaSetup.Core;

public static class PatcherPackage {
	public static string ExecutableName => OperatingSystem.IsWindows() ? "DeltaPatcherCLI.exe" : "DeltaPatcherCLI";

	// Unpacks the Brotli-compressed patcher into destinationDir and returns the executable's path.
	public static async Task<string> ExtractAsync(Stream compressed, string destinationDir, CancellationToken ct) {
		Directory.CreateDirectory(destinationDir);
		var exePath = Path.Combine(destinationDir, ExecutableName);

		await using (var brotli = new BrotliStream(compressed, CompressionMode.Decompress))
		await using (var output = File.Create(exePath)) {
			await brotli.CopyToAsync(output, ct);
		}

		if (!OperatingSystem.IsWindows()) {
			File.SetUnixFileMode(exePath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}

		return exePath;
	}
}