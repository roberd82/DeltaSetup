using System.Text;
using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public readonly record struct PatcherResult(int ExitCode) {
    public bool Succeeded => ExitCode == PatcherExitCodes.Success;
}

public static class PatcherRunner {
    // Runs the patcher and reports each output line as it appears.
    // Cancelling kills the patcher (and anything it started).
    public static async Task<PatcherResult> RunAsync(string exePath, IReadOnlyList<string> args,
                                                    IProgress<string>? output, CancellationToken ct) {
        var info = ProcessRunner.CreateStartInfo(exePath, args);
        info.RedirectStandardInput = true;
        info.StandardOutputEncoding = Encoding.UTF8;
        info.StandardErrorEncoding = Encoding.UTF8;
        info.WorkingDirectory = Path.GetDirectoryName(exePath)!;

        var exitCode = await ProcessRunner.RunAsync(info, output == null ? null : output.Report, ct: ct);
        return new PatcherResult(exitCode);
    }
}
