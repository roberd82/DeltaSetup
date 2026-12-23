using DeltaSetup.Shared;

namespace DeltaSetup.Core;

// The temporary working folder of one install run.
public sealed class Workspace : IDisposable {
	public string Root { get; }
	public string Downloads => Path.Combine(Root, "downloads");
	public string Scripts => Path.Combine(Root, "scripts");

	// Must stay next to "scripts": the patcher looks for it at scripts/../borders.
	public string Borders => Path.Combine(Root, PatcherFiles.BordersFolderName);

	public string Override(int index) => Path.Combine(Root, "override_" + index);
	
	public string PatcherDir => Path.Combine(Root, "patcher");

	private Workspace(string root) {
		Root = root;
	}

	public static Workspace Create() {
		var root = TempFolders.NewPath(TempFolders.InstallerPrefix);
		Directory.CreateDirectory(Path.Combine(root, "downloads"));
		return new Workspace(root);
	}

	public void Dispose() {
		try {
			FileUtil.DeleteDirectory(Root);
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
			// Temp files only; the operating system cleans them up eventually.
		}
	}
}
