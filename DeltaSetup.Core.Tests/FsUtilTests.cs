namespace DeltaSetup.Core.Tests;

public class FsUtilTests {
	[Fact]
	public void Normalize_TrimsTrailingSeparator() {
		var dir = Path.Combine(Path.GetTempPath(), "deltasetup-a");

		Assert.Equal(dir, FsUtil.Normalize(dir + Path.DirectorySeparatorChar));
	}

	[Fact]
	public void Normalize_KeepsRoot() {
		var root = Path.GetPathRoot(Path.GetTempPath())!;

		Assert.Equal(root, FsUtil.Normalize(root));
	}

	[Fact]
	public void Normalize_LeavesRelativePathsAlone() {
		Assert.Equal("steamapps", FsUtil.Normalize("  steamapps "));
	}

	[Fact]
	public void AddUnique_IgnoresDuplicatesWithTrailingSeparator() {
		var dir = Path.Combine(Path.GetTempPath(), "deltasetup-b");
		var list = new List<string>();

		FsUtil.AddUnique(list, dir);
		FsUtil.AddUnique(list, dir + Path.DirectorySeparatorChar);

		Assert.Single(list);
	}
}