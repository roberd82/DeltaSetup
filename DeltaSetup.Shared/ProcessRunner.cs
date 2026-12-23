using System.Diagnostics;

namespace DeltaSetup.Shared;

public static class ProcessRunner {
    // An argument list lets .NET do the quoting, so paths with spaces, quotes
    // or a trailing backslash arrive intact.
    public static ProcessStartInfo CreateStartInfo(string fileName, IEnumerable<string> arguments) {
        var info = new ProcessStartInfo(fileName) {
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments) {
            info.ArgumentList.Add(argument);
        }

        return info;
    }

    // Runs a program to its end, passing on each line it writes, and returns the exit code.
    // Cancelling or running out of time kills the program and anything it started.
    // Throws Win32Exception when it can't be started, TimeoutException when it takes too long.
    public static async Task<int> RunAsync(ProcessStartInfo info, Action<string>? onLine,
                                           TimeSpan? timeout = null, CancellationToken ct = default) {
        // Both streams are always drained: a pipe nobody reads blocks the program forever.
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;

        using var process = new Process();
        process.StartInfo = info;
        var sync = new object();   // the two streams are delivered on different threads

        void Forward(object sender, DataReceivedEventArgs e) {
            if (e.Data != null && onLine != null) {
                lock (sync) {
                    onLine(e.Data);
                }
            }
        }

        process.OutputDataReceived += Forward;
        process.ErrorDataReceived += Forward;
        process.Start();

        if (info.RedirectStandardInput) {
            process.StandardInput.Close();   // nothing to type, and nothing may wait for a key
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);

        if (timeout is { } duration) {
            limit.CancelAfter(duration);
        }

        try {
            // also waits until all redirected output was delivered
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
        } catch (OperationCanceledException) {
            try {
                process.Kill(entireProcessTree: true);
            } catch (InvalidOperationException) {
                // already finished
            }

            ct.ThrowIfCancellationRequested();
            throw new TimeoutException($"\"{info.FileName}\" did not finish in time.");
        }

        return process.ExitCode;
    }
}
