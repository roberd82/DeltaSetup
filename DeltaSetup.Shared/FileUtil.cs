namespace DeltaSetup.Shared;

// File operations that both programs need. Game files are often marked read-only, which would
// make a plain copy, overwrite or delete fail.
public static class FileUtil {
    // Linux paths are case-sensitive; Windows and (usually) macOS are not.
    public static StringComparer PathComparer =>
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    // False when the attribute could not be removed. A missing file is fine.
    public static bool TryClearReadOnly(string path) {
        try {
            var info = new FileInfo(path);

            if (info.Exists && info.IsReadOnly) {
                info.IsReadOnly = false;
            }

            return true;
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return false;
        }
    }

    public static void CopyFile(string source, string destination, bool overwrite = false) {
        TryClearReadOnly(destination);   // if this fails, the copy says why
        File.Copy(source, destination, overwrite);
    }

    public static FileStream CreateFile(string path) {
        TryClearReadOnly(path);
        return File.Create(path);
    }

    // Existing files in the destination are overwritten.
    public static void CopyDirectory(string source, string destination, IReadOnlyCollection<string>? excluded = null) {
        excluded ??= [];
        Directory.CreateDirectory(destination);

        foreach (var file in Directory.GetFiles(source)) {
            if (!excluded.Contains(file, PathComparer)) {
                CopyFile(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
            }
        }

        foreach (var directory in Directory.GetDirectories(source)) {
            if (!excluded.Contains(directory, PathComparer)) {
                CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)), excluded);
            }
        }
    }

    // Does nothing when the folder doesn't exist.
    public static void DeleteDirectory(string path) {
        var directory = new DirectoryInfo(path);

        if (!directory.Exists) {
            return;
        }

        ClearReadOnly(directory);

        foreach (var entry in directory.EnumerateFileSystemInfos("*", SearchOption.AllDirectories)) {
            ClearReadOnly(entry);
        }

        directory.Delete(recursive: true);
    }

    private static void ClearReadOnly(FileSystemInfo entry) {
        try {
            if (entry.Attributes.HasFlag(FileAttributes.ReadOnly)) {
                entry.Attributes &= ~FileAttributes.ReadOnly;
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // the delete that follows reports what is really in the way
        }
    }
}
