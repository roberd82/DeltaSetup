using System.Diagnostics;
using System.Text;

namespace DeltaSetup.Core;

public readonly record struct PatcherResult(int ExitCode) {
    public bool Succeeded => ExitCode == 0;
}

public static class PatcherRunner {
    // Runs the patcher and reports each output line as it appears.
    // Cancelling kills the patcher (and anything it started).
    public static async Task<PatcherResult> RunAsync(string exePath, IReadOnlyList<string> args,
                                                    IProgress<string>? output, CancellationToken ct) {
        var info = new ProcessStartInfo(exePath) {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(exePath)!
        };

        // An argument list lets .NET do the quoting, so paths with spaces, quotes
        // or a trailing backslash arrive intact.
        foreach (var arg in args) {
            info.ArgumentList.Add(arg);
        }

        using var process = new Process();
        process.StartInfo = info;
        process.OutputDataReceived += (_, e) => Forward(e.Data, output);
        process.ErrorDataReceived += (_, e) => Forward(e.Data, output);

        process.Start();
        process.StandardInput.Close();      // nothing to type, and nothing may wait for a key
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try {
            await process.WaitForExitAsync(ct);
        } catch (OperationCanceledException) {
            Kill(process);
            throw;
        }

        // The parameterless overload also waits until all redirected output was delivered.
        await process.WaitForExitAsync(ct);
        return new PatcherResult(process.ExitCode);
    }

    private static void Forward(string? line, IProgress<string>? output) {
        if (line != null) {
            output?.Report(line);
        }
    }

    private static void Kill(Process process) {
        try {
            process.Kill(entireProcessTree: true);
        } catch (InvalidOperationException) {
            // already finished
        }
    }
}