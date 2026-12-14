namespace DeltaSetup.Core;

public enum OfflineKind { Lang, Scripts, Borders, Apktool, Overrides }

public enum InstallStep { Downloading, Extracting, Patching }

public enum InstallItem { None, Patcher, Lang, Scripts, Borders, Apktool, Override }

// Fraction is 0..1, or null when the amount of work is unknown.
// Index and Count (1-based) are only used for the numbered override archives.
public readonly record struct InstallProgress(
    InstallStep Step, InstallItem Item, double? Fraction = null, int Index = 0, int Count = 0);

public enum InstallFailure { None, Download, Extract, Files, PatcherMissing, PatcherStart, PatcherExit }

public sealed record InstallResult(
    InstallFailure Failure, string? Detail = null, int ExitCode = 0, string? LogPath = null) {

    public bool Succeeded => Failure == InstallFailure.None;

    public static InstallResult Success { get; } = new(InstallFailure.None);

    public static InstallResult Failed(InstallFailure failure, string? detail) => new(failure, detail);
}

public sealed record InstallSources(DownloadSource Lang, DownloadSource Scripts, DownloadSource Borders) {
    public static InstallSources Default { get; } = new(Sources.Lang, Sources.Scripts, Sources.Borders);
}

// What the installer needs from the program around it.
public interface IInstallEnvironment {
    // The folder next to the installer, where offline files (lang.7z, ...) may lie.
    string OfflineFolder { get; }

    // "A file next to the installer was found. Use it instead of downloading?"
    Task<bool> UseOfflineAsync(OfflineKind kind);

    // Gives back the path of a runnable patcher (embedded copy unpacked into the workspace).
    Task<string> PreparePatcherAsync(Workspace workspace, CancellationToken ct);

    // Puts the bundled apktool.jar into the folder, if this build has one.
    Task PlaceApktoolAsync(string folder, CancellationToken ct);
}

internal sealed class ProgressAdapter<T>(Action<T> handler) : IProgress<T> {
    public void Report(T value) => handler(value);
}
