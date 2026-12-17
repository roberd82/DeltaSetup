using System.ComponentModel;
using System.Diagnostics;

namespace DeltaSetup.Core;

public static class JavaCheck {
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

	// True when "java -version" can be started from PATH and succeeds.
	public static async Task<bool> IsAvailableAsync(CancellationToken ct = default) {
		var startInfo = new ProcessStartInfo("java") {
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true
		};
		startInfo.ArgumentList.Add("-version");

		try {
			using var process = Process.Start(startInfo);

			if (process == null) {
				return false;
			}

			// The output isn't needed, but it has to be drained.
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();

			using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeout.CancelAfter(Timeout);

			try {
				await process.WaitForExitAsync(timeout.Token);
			} catch (OperationCanceledException) {
				try {
					process.Kill(entireProcessTree: true);
				} catch (InvalidOperationException) {
					// already gone
				}

				ct.ThrowIfCancellationRequested();   // a real cancel propagates
				return false;                        // a timeout just means "not usable"
			}

			return process.ExitCode == 0;
		} catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException) {
			return false;
		}
	}
}