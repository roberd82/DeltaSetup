namespace DeltaSetup.Core.Tests;

public class ArchiveFormatsTests : IDisposable {
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

    public ArchiveFormatsTests() {
        Directory.CreateDirectory(_tmp);
    }

    public void Dispose() {
        Directory.Delete(_tmp, true);
    }

    [Fact]
    public void Priority_Is7z_ThenZip_ThenAlphabetical() {
        var others = ArchiveFormats.Extensions.Skip(2).ToList();

        Assert.Equal([".7z", ".zip"], ArchiveFormats.Extensions.Take(2));
        Assert.Equal(others.Order(StringComparer.Ordinal), others);
    }

    [Fact]
    public void FindFile_PicksTheBestRankedExtension() {
        foreach (var name in new[] { "s.tar", "s.tar.gz", "s.zip", "s.7z" }) {
            File.WriteAllText(Path.Combine(_tmp, name), "");
        }

        Assert.Equal("s.7z", Path.GetFileName(ArchiveFormats.FindFile(_tmp, "s")));
        File.Delete(Path.Combine(_tmp, "s.7z"));
        Assert.Equal("s.zip", Path.GetFileName(ArchiveFormats.FindFile(_tmp, "s")));
        File.Delete(Path.Combine(_tmp, "s.zip"));
        Assert.Equal("s.tar", Path.GetFileName(ArchiveFormats.FindFile(_tmp, "s")));
        File.Delete(Path.Combine(_tmp, "s.tar"));
        Assert.Equal("s.tar.gz", Path.GetFileName(ArchiveFormats.FindFile(_tmp, "s")));
    }

    [Fact]
    public void FindFile_IgnoresOtherFormatsAndMissingFolders() {
        File.WriteAllText(Path.Combine(_tmp, "s.txt"), "");

        Assert.Null(ArchiveFormats.FindFile(_tmp, "s"));
        Assert.Null(ArchiveFormats.FindFile(Path.Combine(_tmp, "nope"), "s"));
    }

    [Fact]
    public void OverridesPerNumber_PickTheBestFormat_AndAcceptAnyArchiveType() {
        foreach (var name in new[] { "override_0.zip", "override_0.7z", "override_1.tar.gz" }) {
            File.WriteAllText(Path.Combine(_tmp, name), "");
        }

        var found = Installer.FindOfflineOverrides(_tmp);

        Assert.Equal(["override_0.7z", "override_1.tar.gz"], found.Select(entry => Path.GetFileName(entry.Path)));
    }
}
