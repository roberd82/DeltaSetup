using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using DeltaSetup.Core;
using DeltaSetup.Gui.Dialogs;

namespace DeltaSetup.Gui;

public sealed class InstallEnvironment(Window owner) : IInstallEnvironment {
	public string OfflineFolder { get; } = FindOfflineFolder();

	public Task<bool> UseOfflineAsync(OfflineKind kind) {
		return Dispatcher.UIThread.InvokeAsync(() => MessageDialog.AskAsync(owner, Strings.OfflineQuestion(kind)));
	}

	public Task<string> PreparePatcherAsync(Workspace workspace, CancellationToken ct) {
		return EmbeddedPatcher.PrepareAsync(workspace, ct);
	}

	public Task PlaceApktoolAsync(string folder, CancellationToken ct) {
		return EmbeddedPatcher.PlaceApktoolAsync(folder, ct);
	}

	private static string FindOfflineFolder() {
		var exe = Environment.ProcessPath;

		// Started through the dotnet host (dotnet run): the build output folder is the best guess.
		if (exe == null || Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) {
			return AppContext.BaseDirectory;
		}

		var folder = Path.GetDirectoryName(exe)!;

		// Inside "Foo.app/Contents/MacOS": use the folder that contains the .app.
		var bundleEnd = folder.IndexOf(".app/Contents/MacOS", StringComparison.Ordinal);

		if (bundleEnd >= 0) {
			return Path.GetDirectoryName(folder[..(bundleEnd + 4)])!;
		}

		return folder;
	}
}
