namespace DeltaSetup.Core.Tests;

public class InstallPathsTests {
	[Fact]
	public void Windows_UsesGameFolder() {
		var state = new WizardState { GamePath = "/games/DELTARUNE" };

		Assert.Equal("/games/DELTARUNE", InstallPaths.LangDestination(state));
	}

	[Fact]
	public void Android_UsesOutputFolder() {
		var state = new WizardState { Platform = Platforms.Android, GamePath = "/games/DELTARUNE", OutputPath = "/out" };

		Assert.Equal("/out", InstallPaths.LangDestination(state));
	}

	[Fact]
	public void MacApp_GoesIntoContentsResources() {
		var tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(tmp, "DELTARUNE.app"));

		try {
			var state = new WizardState { Platform = Platforms.Mac, GamePath = tmp };

			Assert.Equal(Path.Combine(tmp, "DELTARUNE.app", "Contents", "Resources"),
				InstallPaths.LangDestination(state));
		} finally {
			Directory.Delete(tmp, true);
		}
	}
}
