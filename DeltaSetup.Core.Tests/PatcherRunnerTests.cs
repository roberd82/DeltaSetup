namespace DeltaSetup.Core.Tests;

public class PatcherRunnerTests {
    private static (string Exe, string[] Args) Shell(string unixScript, string windowsScript) {
        return OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable("ComSpec") ?? @"C:\Windows\System32\cmd.exe", ["/c", windowsScript])
            : ("/bin/sh", ["-c", unixScript]);
    }

    [Fact]
    public async Task StreamsOutputFromBothStreams_AndReturnsTheExitCode() {
        var (exe, args) = Shell("echo hello; echo oops 1>&2; exit 3", "echo hello & echo oops 1>&2 & exit 3");
        var lines = new List<string>();

        var result = await PatcherRunner.RunAsync(exe, args,
            new SyncProgress<string>(line => { lock (lines) { lines.Add(line); } }), CancellationToken.None);

        Assert.Equal(3, result.ExitCode);
        Assert.False(result.Succeeded);
        Assert.Contains("hello", lines.Select(l => l.Trim()));
        Assert.Contains("oops", lines.Select(l => l.Trim()));
    }

    [Fact]
    public async Task ArgumentsArriveIntact() {
        if (OperatingSystem.IsWindows()) {
            return;     // cmd.exe has its own quoting rules; this check is for Unix
        }

        var lines = new List<string>();
        var args = new[] { "-c", "printf '%s' \"$1\"", "sh", "a b \"c\"" };

        await PatcherRunner.RunAsync("/bin/sh", args,
            new SyncProgress<string>(lines.Add), CancellationToken.None);

        Assert.Equal("a b \"c\"", Assert.Single(lines));
    }

    [Fact]
    public async Task Cancelling_StopsALongRunningProcess() {
        var (exe, args) = Shell("sleep 30", "ping -n 30 127.0.0.1 > nul");
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var started = DateTime.UtcNow;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => PatcherRunner.RunAsync(exe, args, null, cts.Token));

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(10));
    }
}