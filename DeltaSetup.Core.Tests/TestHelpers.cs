using System.Formats.Tar;
using System.IO.Compression;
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
	
	public static string MakeZip(string path, params (string Name, string Content)[] files) {
		using var stream = File.Create(path);
		using var zip = new ZipArchive(stream, ZipArchiveMode.Create);

		foreach (var (name, content) in files) {
			using var writer = new StreamWriter(zip.CreateEntry(name).Open());
			writer.Write(content);
		}

		return path;
	}

	public static string MakeTar(string path, bool gzip, params (string Name, string Content)[] files) {
		using var file = File.Create(path);
		using Stream target = gzip ? new GZipStream(file, CompressionLevel.SmallestSize) : file;
		using var tar = new TarWriter(target);

		foreach (var (name, content) in files) {
			tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) {
				DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
			});
		}

		return path;
	}
}
