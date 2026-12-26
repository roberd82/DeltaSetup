namespace DeltaSetup.Core;

public enum OfflineKind { Lang, Scripts, Borders, Overrides }

// Cancel comes first so that a dialog closed without an answer means Cancel.
public enum RestoreChoice { Cancel, Restore, Keep }

public enum InstallStep { Downloading, Extracting, Restoring, Patching }

public enum InstallItem { None, Patcher, Lang, Scripts, Borders, Override, Backups }

// Fraction is 0..1, or null when the amount of work is unknown.
// Index and Count (1-based) are only used for the numbered override archives.
public readonly record struct InstallProgress(
    InstallStep Step, InstallItem Item, double? Fraction = null, int Index = 0, int Count = 0);

public enum InstallFailure { None, Download, Extract, Files, Restore, PatcherMissing, PatcherStart, PatcherExit, ApktoolMissing, JavaMissing, NoPartsSelected, RestoreCancelled }

public sealed record InstallResult(
    InstallFailure Failure, string? Detail = null, int ExitCode = 0, string? LogPath = null) {

    // For download and extraction failures
    public string? FileName { get; init; }

    // The download stopped before the whole file had arrived.
    public bool DownloadIncomplete { get; init; }

    public bool Succeeded => Failure == InstallFailure.None;

    public static InstallResult Success { get; } = new(InstallFailure.None);

    public static InstallResult Failed(InstallFailure failure, string? detail) => new(failure, detail);
}

public sealed record InstallSources(DownloadSource Lang, DownloadSource Scripts, DownloadSource Borders) {
    public static InstallSources Default { get; } = new(Sources.Lang, Sources.Scripts, Sources.Borders);
}

// What the installer needs from the program around it.
public interface IInstallEnvironment {
    // The folder next to the installer, where offline files (lang.7z, scripts.zip, ...) may lie.
    string OfflineFolder { get; }

    // "A file next to the installer was found. Use it instead of downloading?"
    Task<bool> UseOfflineAsync(OfflineKind kind, string fileName);

    // Gives back the path of a runnable patcher (embedded copy unpacked into the workspace).
    Task<string> PreparePatcherAsync(Workspace workspace, CancellationToken ct);
    
    // "Backups from an earlier installation were found. Restore the original files first?"
    Task<RestoreChoice> ConfirmRestoreBackupsAsync(IReadOnlyList<string> files, bool replacedIfDeclined);
    
    // Is Java usable from PATH? Android packaging runs apktool through it.
    Task<bool> IsJavaAvailableAsync(CancellationToken ct);
}

internal sealed class ProgressAdapter<T>(Action<T> handler) : IProgress<T> {
    public void Report(T value) => handler(value);
}
