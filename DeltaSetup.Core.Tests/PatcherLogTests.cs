namespace DeltaSetup.Core.Tests;

public class PatcherLogTests : IDisposable {
	private readonly string _tmp = Directory.CreateTempSubdirectory("deltasetup-").FullName;

	public void Dispose() => Directory.Delete(_tmp, true);

	private string Log(string content) {
		var path = Path.Combine(_tmp, "log.txt");
		File.WriteAllText(path, content);
		return path;
	}

	[Fact]
	public void ReadsTheFirstLine() {
		var info = PatcherLog.Read(Log("Something broke\r\n\r\nstack trace"));

		Assert.Equal("Something broke", info?.FirstLine);
	}

	[Fact]
	public void LongFirstLine_IsTruncated() {
		var info = PatcherLog.Read(Log(new string('x', 2000)));

		Assert.Equal(513, info?.FirstLine?.Length);
	}

	[Fact]
	public void MissingLog_GivesNull() {
		Assert.Null(PatcherLog.Read(Path.Combine(_tmp, "none.txt")));
	}
}
