using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DeltaSetup.Core;

namespace DeltaSetup.Gui;

public static class EmbeddedPatcher {
	private const string ResourceName = "DeltaSetup.Patcher";

	// Gives back the path of a runnable patcher: the embedded one (unpacked into the
	// workspace), or in debug builds the file named by the DELTASETUP_PATCHER variable.
	public static async Task<string> PrepareAsync(Workspace workspace, CancellationToken ct) {
#if DEBUG
		var devPath = Environment.GetEnvironmentVariable("DELTASETUP_PATCHER");

		if (!string.IsNullOrEmpty(devPath)) {
			return File.Exists(devPath)
				? devPath
				: throw new FileNotFoundException("DELTASETUP_PATCHER points to a missing file.", devPath);
		}
#endif

		await using var resource = typeof(EmbeddedPatcher).Assembly.GetManifestResourceStream(ResourceName)
		                           ?? throw new InvalidOperationException("This build of the installer does not contain the patcher.");

		return await PatcherPackage.ExtractAsync(resource, workspace.PatcherDir, ct);
	}
	
	public static async Task PlaceApktoolAsync(string folder, CancellationToken ct) {
		await using var resource = typeof(EmbeddedPatcher).Assembly.GetManifestResourceStream("DeltaSetup.Apktool");

		if (resource == null) {
			return;     // this build has no bundled apktool
		}

		Directory.CreateDirectory(folder);
		await using var output = File.Create(Path.Combine(folder, "apktool.jar"));
		await resource.CopyToAsync(output, ct);
	}
}
