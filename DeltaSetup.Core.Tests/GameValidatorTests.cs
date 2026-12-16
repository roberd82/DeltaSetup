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
		Assert.False(GameValidator.IsWindowsGameFolder(path));
	}
	[Fact]
	public void ExeAndMenuData_AreAccepted() {
		Directory.CreateDirectory(_tmp);
		File.WriteAllText(Path.Combine(_tmp, "DELTARUNE.exe"), "");
		File.WriteAllText(Path.Combine(_tmp, "data.win"), "");

		Assert.True(GameValidator.IsWindowsGameFolder(_tmp));
	}

	[Fact]
	public void MissingExe_IsRejected() {
		Directory.CreateDirectory(_tmp);
		File.WriteAllText(Path.Combine(_tmp, "data.win"), "");

		Assert.False(GameValidator.IsWindowsGameFolder(_tmp));
	}

	[Fact]
	public void MissingMenuData_IsRejected_EvenWithChapterFolders() {
		Directory.CreateDirectory(Path.Combine(_tmp, "chapter1_windows"));
		File.WriteAllText(Path.Combine(_tmp, "DELTARUNE.exe"), "");
		File.WriteAllText(Path.Combine(_tmp, "chapter1_windows", "data.win"), "");

		Assert.False(GameValidator.IsWindowsGameFolder(_tmp));
	}

	[Fact]
	public void Mac_NeedsTheMenuDataFileOnly() {
		Directory.CreateDirectory(Path.Combine(_tmp, "chapter1_mac"));
		File.WriteAllText(Path.Combine(_tmp, "chapter1_mac", "game.ios"), "");
		Assert.False(GameValidator.IsValidGameFolder(Platforms.Mac, _tmp));

		File.WriteAllText(Path.Combine(_tmp, "game.ios"), "");
		Assert.True(GameValidator.IsValidGameFolder(Platforms.Mac, _tmp));
	}
}