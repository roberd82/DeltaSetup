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
	[InlineData("relative/folder")]
	public void EmptyPaths_AreRejected(string? path) {
		Assert.False(GameValidator.IsWindowsGameFolder(path));
	}
	[Fact]
	public void MissingExe_IsRejected() {
		Directory.CreateDirectory(_tmp);
		File.WriteAllText(Path.Combine(_tmp, "data.win"), "");

		Assert.False(GameValidator.IsWindowsGameFolder(_tmp));
	}
}
