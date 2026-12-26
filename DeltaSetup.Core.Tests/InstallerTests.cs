using DeltaSetup.Shared;

namespace DeltaSetup.Core.Tests;

internal sealed class FakeEnvironment(string offlineFolder, string patcherPath) : IInstallEnvironment {
    public bool OfflineAnswer { get; set; } = true;
    public List<OfflineKind> Asked { get; } = [];
    public Exception? PatcherError { get; set; }

    public string OfflineFolder => offlineFolder;
    
    public RestoreChoice RestoreAnswer { get; set; } = RestoreChoice.Restore;
    public List<string[]> RestoreOffered { get; } = [];

    public List<bool> ReplaceWarnings { get; } = [];
    
    public bool JavaAvailable { get; set; } = true;

    public Task<bool> IsJavaAvailableAsync(CancellationToken ct) => Task.FromResult(JavaAvailable);

    public Task<RestoreChoice> ConfirmRestoreBackupsAsync(IReadOnlyList<string> files, bool replacedIfDeclined) {
        RestoreOffered.Add([.. files]);
        ReplaceWarnings.Add(replacedIfDeclined);
        return Task.FromResult(RestoreAnswer);
    }

    public Task<bool> UseOfflineAsync(OfflineKind kind, string fileName) {
        Asked.Add(kind);
        return Task.FromResult(OfflineAnswer);
    }

    public Task<string> PreparePatcherAsync(Workspace workspace, CancellationToken ct) {
        return PatcherError == null
            ? Task.FromResult(patcherPath)
            : Task.FromException<string>(PatcherError);
    }
}

[Collection("Processes")]
public sealed class InstallerTests : IDisposable {
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));
    private readonly string _offline;
    private readonly string _game;

    public InstallerTests() {
        _offline = Path.Combine(_tmp, "offline");
        _game = Path.Combine(_tmp, "game");
        Directory.CreateDirectory(_offline);
        Directory.CreateDirectory(_game);
    }

    public void Dispose() {
        if (Directory.Exists(_tmp)) {
            Directory.Delete(_tmp, true);
        }
    }

    // The platform is spelled out: the default one depends on the system running the tests.
    private WizardState NewState() => new() { Platform = Platforms.Windows, GamePath = _game };

    // Nothing listens on port 1, so any attempt to download fails fast.
    private static InstallSources Unreachable() => new(
        new DownloadSource("lang.7z", "http://127.0.0.1:1/x", "http://127.0.0.1:1/x"),
        new DownloadSource("scripts.7z", "http://127.0.0.1:1/x", "http://127.0.0.1:1/x"),
        new DownloadSource("borders.7z", "http://127.0.0.1:1/x", "http://127.0.0.1:1/x"));

    private void OfflineFile(string name, params (string Name, string Content)[] files) {
        Archives.Make7z(Path.Combine(_offline, name), files);
    }

    // A stand-in for the real patcher: records its arguments, optionally writes a log, exits with a code.
    private string MakeFakePatcher(int exitCode, string? logLine = null) {
        var dir = Path.Combine(_tmp, "fake-patcher");
        Directory.CreateDirectory(dir);

        if (OperatingSystem.IsWindows()) {
            var cmd = Path.Combine(dir, "patcher.cmd");
            var lines = new List<string> { "@echo off", "echo patching %*" };

            if (logLine != null) {
                lines.AddRange([
                    ":next", "if \"%~1\"==\"\" goto done",
                    $"if \"%~1\"==\"--log\" echo {logLine}> \"%~2\"",
                    "shift", "goto next", ":done"
                ]);
            }

            lines.Add($"exit /b {exitCode}");
            File.WriteAllLines(cmd, lines);
            return cmd;
        }

        var script = Path.Combine(dir, "patcher.sh");
        var content = new List<string> {
            "#!/bin/sh",
            "echo patching",
            $"printf '%s\\n' \"$@\" > '{dir}/args.txt'"
        };

        if (logLine != null) {
            content.Add("while [ $# -gt 0 ]; do [ \"$1\" = --log ] && log=$2; shift; done");
            content.Add($"printf '%s\\n\\nmore details' '{logLine}' > \"$log\"");
        }

        content.Add($"exit {exitCode}");
        File.WriteAllLines(script, content);
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return script;
    }

    [Fact]
    public async Task Success_UnpacksLangIntoGameFolder_AndAsksAboutEachOfflineFile() {
        OfflineFile("lang.7z", ("lang/english.txt", "hi"));
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewState(), null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("hi", await File.ReadAllTextAsync(Path.Combine(_game, "lang", "english.txt")));
        Assert.Equal(new[] { OfflineKind.Lang, OfflineKind.Scripts }, env.Asked);
    }

    [Fact]
    public async Task PatcherFailure_ReportsExitCodeAndFirstLogLine() {
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var state = NewState();
        state.SkipLangFiles = true;
        var env = new FakeEnvironment(_offline, MakeFakePatcher(2, "boom"));

        var result = await new Installer(env, Unreachable()).RunAsync(state, null, null, CancellationToken.None);

        Assert.Equal(InstallFailure.PatcherExit, result.Failure);
        Assert.Equal(2, result.ExitCode);
        Assert.Equal("boom", result.Detail);
        Assert.Contains("DeltaSetup-patcher-", result.LogPath);
        File.Delete(result.LogPath!);
    }

    [Fact]
    public async Task NothingOffline_AndNoNetwork_ReportsDownloadFailure_WithoutTouchingTheGame() {
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewState(), null, null, CancellationToken.None);

        Assert.Equal(InstallFailure.Download, result.Failure);
        Assert.Empty(Directory.GetFileSystemEntries(_game));
    }

    [Fact]
    public async Task PatcherReceivesTheExpectedArguments() {
        if (OperatingSystem.IsWindows()) {
            return;     // the argument file is written by the Unix script
        }

        OfflineFile("scripts.7z", ("one.csx", "//"));
        OfflineFile("borders.7z", ("b.png", "x"));
        var state = NewState();
        state.SkipLangFiles = true;
        state.UseBorders = true;
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        await new Installer(env, Unreachable()).RunAsync(state, null, null, CancellationToken.None);

        var args = await File.ReadAllLinesAsync(Path.Combine(_tmp, "fake-patcher", "args.txt"));

        Assert.Equal("--game", args[0]);
        Assert.Equal(_game, args[1]);
        Assert.Equal("--scripts", args[2]);
        Assert.EndsWith("scripts", args[3]);
        Assert.Equal("--borders", args[^1]);
    }

    [Fact]
    public void OfflineOverrides_AreSortedNumerically_AndBadNamesIgnored() {
        foreach (var name in new[] { "override_10.7z", "override_2.7z", "override_x.7z", "override_-1.7z" }) {
            File.WriteAllText(Path.Combine(_offline, name), "");
        }

        var found = Installer.FindOfflineOverrides(_offline);

        Assert.Equal([2, 10], found.Select(entry => entry.Index));
    }

    private void WriteBackupPair(string folder, string current, string backup) {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "data.win"), current);
        File.WriteAllText(Path.Combine(folder, "data.win.bak"), backup);
    }

    private WizardState NewStateWithoutLang() =>
        new() { Platform = Platforms.Windows, GamePath = _game, SkipLangFiles = true };

    [Fact]
    public async Task ExistingBackups_AreRestoredAndKept_WhenTheUserAgrees() {
        WriteBackupPair(_game, "patched", "original");
        WriteBackupPair(Path.Combine(_game, "chapter1_windows"), "patched1", "original1");
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewStateWithoutLang(), null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("original", File.ReadAllText(Path.Combine(_game, "data.win")));
        Assert.Equal("original1", File.ReadAllText(Path.Combine(_game, "chapter1_windows", "data.win")));
        Assert.Equal("original", File.ReadAllText(Path.Combine(_game, "data.win.bak")));
        Assert.Equal("original1", File.ReadAllText(Path.Combine(_game, "chapter1_windows", "data.win.bak")));
        Assert.Single(env.RestoreOffered);
        Assert.Equal(2, env.RestoreOffered[0].Length);
    }

    [Fact]
    public async Task ExistingBackups_AreLeftAlone_WhenTheUserDeclines() {
        WriteBackupPair(_game, "patched", "original");
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0)) { RestoreAnswer = RestoreChoice.Keep };

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewStateWithoutLang(), null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("patched", File.ReadAllText(Path.Combine(_game, "data.win")));
        Assert.Equal("original", await File.ReadAllTextAsync(Path.Combine(_game, "data.win.bak")));
    }

    [Fact]
    public async Task CancellingTheRestoreQuestion_ChangesNothing() {
        WriteBackupPair(_game, "patched", "original");
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0)) { RestoreAnswer = RestoreChoice.Cancel };

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewStateWithoutLang(), null, null, CancellationToken.None);

        Assert.Equal(InstallFailure.RestoreCancelled, result.Failure);
        Assert.Empty(env.Asked);
        Assert.Equal("patched", await File.ReadAllTextAsync(Path.Combine(_game, "data.win")));
        Assert.Equal("original", await File.ReadAllTextAsync(Path.Combine(_game, "data.win.bak")));
    }

    [Fact]
    public async Task Backups_AreNotRestored_WhenTheDownloadFails() {
        WriteBackupPair(_game, "patched", "original");
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewStateWithoutLang(), null, null, CancellationToken.None);

        Assert.Equal(InstallFailure.Download, result.Failure);
        Assert.Equal("patched", File.ReadAllText(Path.Combine(_game, "data.win")));
        Assert.True(File.Exists(Path.Combine(_game, "data.win.bak")));
    }

    [Fact]
    public async Task ExistingLangFolder_IsReplacedNotMerged() {
        Directory.CreateDirectory(Path.Combine(_game, "lang"));
        await File.WriteAllTextAsync(Path.Combine(_game, "lang", "old.txt"), "old");
        OfflineFile("lang.7z", ("lang/english.txt", "hi"));
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));

        var result = await new Installer(env, Unreachable())
            .RunAsync(NewState(), null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(File.Exists(Path.Combine(_game, "lang", "old.txt")));
        Assert.Equal("hi", await File.ReadAllTextAsync(Path.Combine(_game, "lang", "english.txt")));
    }

    [Fact]
    public async Task SkippingLangFiles_LeavesAnExistingLangFolderAlone() {
        Directory.CreateDirectory(Path.Combine(_game, "lang"));
        await File.WriteAllTextAsync(Path.Combine(_game, "lang", "old.txt"), "old");
        OfflineFile("scripts.7z", ("one.csx", "//"));
        var env = new FakeEnvironment(_offline, MakeFakePatcher(0));
        var state = NewState();
        state.SkipLangFiles = true;

        var result = await new Installer(env, Unreachable()).RunAsync(state, null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("old", await File.ReadAllTextAsync(Path.Combine(_game, "lang", "old.txt")));
    }
}
