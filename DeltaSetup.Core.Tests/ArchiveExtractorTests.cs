using System.Text;
using SharpCompress.Common;
using SharpCompress.Writers;
using SharpCompress.Writers.SevenZip;

namespace DeltaSetup.Core.Tests;

public class ArchiveExtractorTests : IDisposable {
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

    public ArchiveExtractorTests() {
        Directory.CreateDirectory(_tmp);
    }

    public void Dispose() {
        if (Directory.Exists(_tmp)) {
            Directory.Delete(_tmp, true);
        }
    }

    // ReSharper disable once InconsistentNaming
    private string Make7z(string name, params (string Name, string Content)[] files) {
        var path = Path.Combine(_tmp, name);
        using var stream = File.Create(path);
        using var writer = WriterFactory.OpenWriter(stream, ArchiveType.SevenZip,
            new SevenZipWriterOptions(CompressionType.LZMA2) { CompressHeader = true });

        foreach (var (entryName, content) in files) {
            using var data = new MemoryStream(Encoding.UTF8.GetBytes(content));
            writer.Write(entryName, data, DateTime.UtcNow);
        }

        return path;
    }

    [Fact]
    public async Task ExtractsFilesAndSubfolders_IntoNewFolder() {
        var archive = Make7z("a.7z", ("one.txt", "1"), ("sub/two.txt", "2"));
        var dest = Path.Combine(_tmp, "out");

        await ArchiveExtractor.ExtractAsync(archive, dest, null, CancellationToken.None);

        Assert.Equal("1", await File.ReadAllTextAsync(Path.Combine(dest, "one.txt")));
        Assert.Equal("2", await File.ReadAllTextAsync(Path.Combine(dest, "sub", "two.txt")));
    }

    [Fact]
    public async Task ReportsEveryFile() {
        var archive = Make7z("a.7z", ("one.txt", "1"), ("sub/two.txt", "2"));
        var reports = new List<ExtractProgress>();

        await ArchiveExtractor.ExtractAsync(archive, Path.Combine(_tmp, "out"),
            new SyncProgress<ExtractProgress>(reports.Add), CancellationToken.None);

        Assert.Equal(2, reports[^1].Done);
        Assert.Equal(2, reports[^1].Total);
    }

    [Fact]
    public async Task MissingArchive_Throws() {
        await Assert.ThrowsAsync<FileNotFoundException>(() => ArchiveExtractor.ExtractAsync(
            Path.Combine(_tmp, "nope.7z"), Path.Combine(_tmp, "out"), null, CancellationToken.None));
    }

    [Fact]
    public async Task CorruptArchive_ThrowsExtractException() {
        var path = Path.Combine(_tmp, "bad.7z");
        await File.WriteAllTextAsync(path, "this is not a 7z archive");

        await Assert.ThrowsAsync<ExtractException>(() => ArchiveExtractor.ExtractAsync(
            path, Path.Combine(_tmp, "out"), null, CancellationToken.None));
    }

    [Fact]
    public async Task Cancelled_ThrowsCancellation() {
        var archive = Make7z("a.7z", ("one.txt", "1"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ArchiveExtractor.ExtractAsync(
            archive, Path.Combine(_tmp, "out"), null, cts.Token));
    }
    
    [Fact]
    public async Task ExtractsZip() {
        var archive = Archives.MakeZip(Path.Combine(_tmp, "a.zip"), ("one.txt", "1"), ("sub/two.txt", "2"));
        var dest = Path.Combine(_tmp, "out");

        await ArchiveExtractor.ExtractAsync(archive, dest, null, CancellationToken.None);

        Assert.Equal("1", await File.ReadAllTextAsync(Path.Combine(dest, "one.txt")));
        Assert.Equal("2", await File.ReadAllTextAsync(Path.Combine(dest, "sub", "two.txt")));
    }

    [Theory]
    [InlineData("a.tar", false)]
    [InlineData("a.tar.gz", true)]
    [InlineData("a.tgz", true)]
    public async Task ExtractsTarVariants(string name, bool gzip) {
        var archive = Archives.MakeTar(Path.Combine(_tmp, name), gzip, ("one.txt", "1"), ("sub/two.txt", "2"));
        var dest = Path.Combine(_tmp, "out");

        await ArchiveExtractor.ExtractAsync(archive, dest, null, CancellationToken.None);

        Assert.Equal("1", await File.ReadAllTextAsync(Path.Combine(dest, "one.txt")));
        Assert.Equal("2", await File.ReadAllTextAsync(Path.Combine(dest, "sub", "two.txt")));
    }
}
