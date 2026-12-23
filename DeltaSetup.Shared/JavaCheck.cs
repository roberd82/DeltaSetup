using System.ComponentModel;

namespace DeltaSetup.Shared;

public static class JavaCheck {
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // True when "java -version" can be started from PATH and succeeds.
    public static async Task<bool> IsAvailableAsync(CancellationToken ct = default) {
        try {
            var info = ProcessRunner.CreateStartInfo("java", ["-version"]);
            return await ProcessRunner.RunAsync(info, null, Timeout, ct) == 0;
        } catch (Exception ex) when (ex is Win32Exception or InvalidOperationException
                                        or IOException or TimeoutException) {
            return false;
        }
    }
}
