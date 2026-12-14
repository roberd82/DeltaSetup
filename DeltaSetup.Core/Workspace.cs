namespace DeltaSetup.Core;

// The temporary working folder of one install run.
public sealed class Workspace : IDisposable {
	public string Root { get; }
	public string Downloads => Path.Combine(Root, "downloads");
	public string Scripts => Path.Combine(Root, "scripts");

	// Must stay next to "scripts": the patcher looks for it at scripts/../borders.
	public string Borders => Path.Combine(Root, "borders");

	public string Override(int index) => Path.Combine(Root, "override_" + index);
	
	public string PatcherDir => Path.Combine(Root, "patcher");

	private Workspace(string root) {
		Root = root;
	}

	public static Workspace Create() {
		var root = Path.Combine(Path.GetTempPath(), "DeltaSetup-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(root, "downloads"));
		return new Workspace(root);
	}

	public void Dispose() {
		if (!Directory.Exists(Root)) {
			return;
		}

		try {
			// Extracted game files can be read-only, which would make the delete fail.
			foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories)) {
				File.SetAttributes(file, FileAttributes.Normal);
			}

			Directory.Delete(Root, true);
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
			// Temp files only; the operating system cleans them up eventually.
		}
	}
}
