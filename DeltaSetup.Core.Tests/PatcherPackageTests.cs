using System.IO.Compression;

namespace DeltaSetup.Core.Tests;

public class PatcherPackageTests : IDisposable {
	private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

	public void Dispose() {
		if (Directory.Exists(_tmp)) {
			Directory.Delete(_tmp, true);
		}
	}

	private static MemoryStream Compress(byte[] data) {
		var buffer = new MemoryStream();

		using (var brotli = new BrotliStream(buffer, CompressionLevel.Fastest, leaveOpen: true)) {
			brotli.Write(data);
		}

		buffer.Position = 0;
		return buffer;
	}

	[Fact]
	public async Task ExtractsTheExactBytes() {
		var data = Enumerable.Range(0, 50_000).Select(i => (byte)(i % 253)).ToArray();

		var path = await PatcherPackage.ExtractAsync(Compress(data), Path.Combine(_tmp, "patcher"), CancellationToken.None);

		Assert.Equal(PatcherPackage.ExecutableName, Path.GetFileName(path));
		Assert.Equal(data, await File.ReadAllBytesAsync(path));
	}

	[Fact]
	public async Task ExtractedFileIsExecutableOnUnix() {
		var path = await PatcherPackage.ExtractAsync(Compress([1, 2, 3]), Path.Combine(_tmp, "patcher"), CancellationToken.None);

		if (!OperatingSystem.IsWindows()) {
			Assert.True(File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserExecute));
		}
	}
}