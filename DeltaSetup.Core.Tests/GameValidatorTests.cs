namespace DeltaSetup.Core.Tests;

public class GameValidatorTests : IDisposable {
	private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));

	public void Dispose() {
		if (Directory.Exists(_tmp)) {
			Directory.Delete(_tmp, true);
		}
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void EmptyPaths_AreRejected(string? path) {
		Assert.False(GameValidator.IsFullGameFolder(path));
	}

	[Fact]
	public void ExeAndChapter5Data_AreAccepted() {
		Directory.CreateDirectory(Path.Combine(_tmp, "chapter5_windows"));
		File.WriteAllText(Path.Combine(_tmp, "DELTARUNE.exe"), "");
		File.WriteAllText(Path.Combine(_tmp, "chapter5_windows", "data.win"), "");

		Assert.True(GameValidator.IsFullGameFolder(_tmp));
	}

	[Fact]
	public void MissingExe_IsRejected() {
		Directory.CreateDirectory(Path.Combine(_tmp, "chapter5_windows"));
		File.WriteAllText(Path.Combine(_tmp, "chapter5_windows", "data.win"), "");

		Assert.False(GameValidator.IsFullGameFolder(_tmp));
	}
}