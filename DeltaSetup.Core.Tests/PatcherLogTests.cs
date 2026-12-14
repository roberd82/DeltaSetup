namespace DeltaSetup.Core.Tests;

public class PatcherLogTests : IDisposable {
	private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

	public PatcherLogTests() {
		Directory.CreateDirectory(_tmp);
	}

	public void Dispose() {
		if (Directory.Exists(_tmp)) {
			Directory.Delete(_tmp, true);
		}
	}

	private static readonly DateTime LongAgo = DateTime.UtcNow.AddDays(-1);

	[Fact]
	public void ReturnsFirstLine_WithEitherLineEnding() {
		File.WriteAllText(Path.Combine(_tmp, PatcherLog.FileName), "Something broke\r\n\r\nstack trace");

		var info = PatcherLog.Find(_tmp, LongAgo);

		Assert.NotNull(info);
		Assert.Equal("Something broke", info.FirstLine);
	}

	[Fact]
	public void TruncatesVeryLongFirstLines() {
		File.WriteAllText(Path.Combine(_tmp, PatcherLog.FileName), new string('x', 2000));

		var info = PatcherLog.Find(_tmp, LongAgo);

		Assert.Equal(513, info!.FirstLine!.Length);
	}

	[Fact]
	public void IgnoresLogsOlderThanTheRun() {
		File.WriteAllText(Path.Combine(_tmp, PatcherLog.FileName), "old failure");

		Assert.Null(PatcherLog.Find(_tmp, DateTime.UtcNow.AddMinutes(5)));
	}

	[Fact]
	public void FindsTheLogInsideAMacAppBundle() {
		var resources = Path.Combine(_tmp, "DELTARUNE.app", "Contents", "Resources");
		Directory.CreateDirectory(resources);
		File.WriteAllText(Path.Combine(resources, PatcherLog.FileName), "mac failure");

		var info = PatcherLog.Find(_tmp, LongAgo);

		Assert.Equal("mac failure", info!.FirstLine);
	}

	[Fact]
	public void ReturnsNullWhenThereIsNoLog() {
		Assert.Null(PatcherLog.Find(_tmp, LongAgo));
	}
}