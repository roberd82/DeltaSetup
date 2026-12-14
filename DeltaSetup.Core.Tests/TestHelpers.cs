using System.Text;
using SharpCompress.Common;
using SharpCompress.Writers;
using SharpCompress.Writers.SevenZip;

namespace DeltaSetup.Core.Tests;

internal sealed class SyncProgress<T>(Action<T> handler) : IProgress<T> {
	public void Report(T value) => handler(value);
}

internal static class Archives {
	public static string Make7z(string path, params (string Name, string Content)[] files) {
		using var stream = File.Create(path);
		using var writer = WriterFactory.OpenWriter(stream, ArchiveType.SevenZip,
			new SevenZipWriterOptions(CompressionType.LZMA2) { CompressHeader = true });

		foreach (var (name, content) in files) {
			using var data = new MemoryStream(Encoding.UTF8.GetBytes(content));
			writer.Write(name, data, DateTime.UtcNow);
		}

		return path;
	}
}