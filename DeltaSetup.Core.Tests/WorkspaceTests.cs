namespace DeltaSetup.Core.Tests;

public class WorkspaceTests {
	[Fact]
	public void Create_MakesDownloadsFolder_AndDisposeRemovesEverything() {
		string root;

		using (var workspace = Workspace.Create()) {
			root = workspace.Root;
			Assert.True(Directory.Exists(workspace.Downloads));

			// A read-only file must not stop the cleanup.
			Directory.CreateDirectory(workspace.Scripts);
			var file = Path.Combine(workspace.Scripts, "locked.txt");
			File.WriteAllText(file, "x");
			File.SetAttributes(file, FileAttributes.ReadOnly);
		}

		Assert.False(Directory.Exists(root));
	}

	[Fact]
	public void BordersFolder_IsNextToScripts() {
		using var workspace = Workspace.Create();

		Assert.Equal(Path.GetDirectoryName(workspace.Scripts), Path.GetDirectoryName(workspace.Borders));
	}
}
