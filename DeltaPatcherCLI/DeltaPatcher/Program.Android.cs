using System.ComponentModel;
using System.Reflection;
using DeltaSetup.Shared;

namespace DeltaPatcherCLI;

internal partial class Program
{
    private sealed record AndroidPackaging(string ApktoolPath, string OutputDir, string Yml, string Manifest);

    private static readonly TimeSpan JavaCheckTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ApktoolTimeout = TimeSpan.FromMinutes(20);

    private static Stream GetEmbeddedFileStream(string resourceName) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream($"DeltaPatcherCLI.{resourceName}")
        ?? throw new FileNotFoundException($"Resource '{resourceName}' not found.");

    private static string ReadEmbeddedText(string resourceName)
    {
        using var reader = new StreamReader(GetEmbeddedFileStream(resourceName));
        return reader.ReadToEnd();
    }
    
    private static void RunCommand(TimeSpan timeout, string fileName, params string[] arguments)
    {
        var startInfo = ProcessRunner.CreateStartInfo(fileName, arguments);
        int exitCode;

        try
        {
            exitCode = ProcessRunner.RunAsync(startInfo, line => WriteLine(line), timeout).GetAwaiter().GetResult();
        }
        catch (Win32Exception ex)
        {
            // typically: the program isn't installed or isn't in PATH
            throw new InvalidOperationException(
                string.Format(LocalizedText.CommandNotStarted, fileName, ex.Message), ex);
        }
        catch (TimeoutException)
        {
            throw new TimeoutException(string.Format(LocalizedText.CommandTimedOut, fileName));
        }

        if (exitCode != 0)
            throw new InvalidOperationException(string.Format(LocalizedText.CommandFailed, fileName, exitCode));
    }

    private static AndroidPackaging PrepareAndroidPackaging(string outputPath)
    {
        // Fail now rather than after all chapters are patched; also logs the Java version.
        RunCommand(JavaCheckTimeout, "java", "-version");

        var apktoolPath = Path.Join(Path.GetDirectoryName(Environment.ProcessPath), PatcherFiles.ApktoolFileName);

        if (!File.Exists(apktoolPath))
            throw new FileNotFoundException(LocalizedText.ApkToolMissing);

        var outputDir = Path.Join(outputPath, PatcherFiles.PacksFolderName);
        Directory.CreateDirectory(outputDir);

        return new AndroidPackaging(apktoolPath, outputDir,
            ReadEmbeddedText("apktool.yml"), ReadEmbeddedText("AndroidManifest.xml"));
    }

    // Videos aren't part of the packs, and backups of the original data would only bloat them.
    private static string[] NotPacked(string chapterDir) =>
        [Path.Join(chapterDir, GameLayout.VideoFolderName),
         .. Directory.GetFiles(chapterDir, "*" + PatcherFiles.BackupExtension)];

    // Only what ends up in a pack: the data file of the menu and the chapter folders, without the above.
    private static long EstimateAndroidSize(string gamePath)
    {
        long total = 0;

        foreach (var part in _filesToPatch)
        {
            if (part == GameParts.Menu)
            {
                total += new FileInfo(DataFilePath(gamePath, part)).Length;
                continue;
            }

            var chapterDir = Path.Join(gamePath, GameParts.FolderName(part, SourcePlatform));
            total += GetDirectorySize(chapterDir, NotPacked(chapterDir));
        }

        return total;
    }

    private static long GetDirectorySize(string path, IReadOnlyCollection<string> excluded)
    {
        long size = 0;

        foreach (var file in Directory.EnumerateFiles(path))
        {
            if (!excluded.Contains(file, FileUtil.PathComparer))
                size += new FileInfo(file).Length;
        }

        foreach (var dir in Directory.EnumerateDirectories(path))
        {
            if (!excluded.Contains(dir, FileUtil.PathComparer))
                size += GetDirectorySize(dir, excluded);
        }

        return size;
    }

    private static void CopyGameForPacking(string gamePath, string tmpGameDir)
    {
        Directory.CreateDirectory(tmpGameDir);

        foreach (var part in _filesToPatch)
        {
            if (part == GameParts.Menu)
            {
                FileUtil.CopyFile(DataFilePath(gamePath, part),
                    Path.Join(tmpGameDir, SourcePlatform.DataName), overwrite: true);
                continue;
            }

            var chapterDir = GameParts.FolderName(part, SourcePlatform);
            var source = Path.Join(gamePath, chapterDir);
            FileUtil.CopyDirectory(source, Path.Join(tmpGameDir, chapterDir), NotPacked(source));
        }
    }

    private static async Task PackageAndroidAsync(AndroidPackaging android, string gamePath)
    {
        WriteLine("\n-----------------------------------");
        WriteLine(LocalizedText.PackagingPacks1);

        foreach (var part in _filesToPatch)
        {
            var packName = part == GameParts.Menu ? "selector" : GameParts.FolderName(part, _targetPlatform);
            WriteLine($"- {packName}.pack");

            var chWorkDir = Path.Join(ProgramTmpPath, packName);    // work dir for the current pack
            var chAssetsDir = Path.Join(chWorkDir, "assets");       // assets dir in work dir
            var dataPath = Path.Join(chAssetsDir, _targetPlatform.DataName);
            Directory.CreateDirectory(chWorkDir);

            if (part == GameParts.Menu)
            {
                Directory.CreateDirectory(chAssetsDir);
                File.Move(Path.Join(gamePath, SourcePlatform.DataName), dataPath);
            }
            else
            {
                Directory.Move(Path.Join(gamePath, GameParts.FolderName(part, SourcePlatform)), chAssetsDir);
                File.Move(Path.Join(chAssetsDir, SourcePlatform.DataName),
                    Path.Join(chAssetsDir, _targetPlatform.DataName));
            }

            await File.WriteAllTextAsync(Path.Join(chWorkDir, "apktool.yml"),
                android.Yml + "\napkFileName: " + packName + ".pack");
            await File.WriteAllTextAsync(Path.Join(chWorkDir, "AndroidManifest.xml"),
                part == GameParts.Menu && _filesToPatch.Count > 1
                    ? android.Manifest.Replace("android:largeHeap=\"true\"", "")
                    : android.Manifest);
            RunCommand(ApktoolTimeout, "java", "-jar", android.ApktoolPath, "b", chWorkDir,
                "-o", $"{Path.Join(android.OutputDir, packName)}.pack");
            WriteLine(LocalizedText.Done1);
            FileUtil.DeleteDirectory(chWorkDir);
        }
    }
}
