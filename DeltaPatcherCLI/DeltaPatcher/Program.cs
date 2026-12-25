using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis.Scripting;
using UndertaleModLib;
using UndertaleModLib.Scripting;
using DeltaSetup.Shared;

namespace DeltaPatcherCLI;

internal partial class Program
{
    // One folder per run, so two patchers (or a leftover of a killed one) never trip over each other.
    public static readonly string ProgramTmpPath = TempFolders.NewPath(TempFolders.PatcherPrefix);

    // Message boxes only when a person is at this console; see ScriptGlobals.ShowMessage.
    internal static bool UseNativeDialogs => OperatingSystem.IsWindows() && !Console.IsOutputRedirected;

    private static ScriptOptions _scriptOptions = ScriptOptions.Default;
    private static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    private static readonly StringBuilder OutputTextBuilder = new();
    private static bool _writeOutputToFile = true;
    private static GamePlatform _targetPlatform = GamePlatform.Windows;

    private static GamePlatform SourcePlatform { get => field is GamePlatform.NotSet ? _targetPlatform : field; set; } = GamePlatform.NotSet;
    private static bool _makeBackups;
    private static bool _addBorders;
    private static volatile bool _committing;
    private static List<int> _filesToPatch = [];      // 0 = menu, number = chapter number

    private static async Task<int> Main(string[] args)
    {
        var exitCode = await RunAsync(args);
        Environment.Exit(exitCode);     // scripts or native libraries may leave foreground threads behind
        return exitCode;
    }

    private static async Task<int> RunAsync(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; }
        catch (IOException) { } // no console attached; the redirected stream still gets UTF-8

        Console.CancelKeyPress += (_, e) =>
        {
            // Ctrl+C in the middle of the file swap would leave the game without its data files.
            if (_committing)
                e.Cancel = true;
        };

        // "DeltaPatcher" is the fixed folder old versions used
        TempFolders.SweepStale(TempFolders.PatcherPrefix, legacyName: "DeltaPatcher");

        string gamePath;
        var logDirectory = "";      // where the failure log goes unless --log says otherwise
        var options = new Arguments();
        var quickEditDisabled = false;
        var succeeded = false;
        List<PendingFile> pending = [];     // filled before the first byte is patched, so the catch block can clean up

        try
        {
            WriteLine(LocalizedText.Welcome1);
            WriteLine(string.Format(LocalizedText.Version1, Version));
            WriteLine(LocalizedText.DevelopedBy1);
            WriteLine("-----------------------------------");

            if (ParseArguments(args, options) is { } exitCode)
                return exitCode;

            gamePath = options.GamePath;
            var scriptsPath = options.ScriptsPath;
            var outputPath = options.OutputPath ?? gamePath;
            logDirectory = gamePath;    // the game folder as the user gave it, not the temporary copy Android builds work on

            if (string.IsNullOrEmpty(gamePath) || string.IsNullOrEmpty(scriptsPath))
            {
                WriteUsage();
                return args.Length == 0 ? PatcherExitCodes.Success : PatcherExitCodes.BadArguments;
            }

            if (!ValidatePaths(gamePath, scriptsPath))
            {
                WriteLine(LocalizedText.PathError1);
                return PatcherExitCodes.BadArguments;
            }

            _scriptOptions = ScriptOptions.Default
                            .AddImports("UndertaleModLib", "UndertaleModLib.Models",
                                        "UndertaleModLib.Compiler", "UndertaleModLib.Decompiler",
                                        "UndertaleModLib.Util", "ImageMagick",
                                        "System", "System.IO", "System.Collections.Generic",
                                        "System.Text.RegularExpressions")
                            .AddReferences(typeof(UndertaleObject).GetTypeInfo().Assembly,
                                           typeof(Program).GetTypeInfo().Assembly,
                                           typeof(System.Text.RegularExpressions.Regex).GetTypeInfo().Assembly,
                                           typeof(Underanalyzer.Decompiler.DecompileContext).Assembly,
                                           typeof(ImageMagick.MagickImage).GetTypeInfo().Assembly)
                            .WithFileEncoding(Encoding.UTF8);

            ConsoleQuickEditSwitcher.SwitchQuickMode(false);
            quickEditDisabled = true;

            _addBorders = _targetPlatform.AddBorders ?? _addBorders;
            
            if (_addBorders)
            {
                // the scripts look for the borders next to their own folder, so that is where they go
                var borders = options.BordersPath ?? Path.Join(scriptsPath, "..", PatcherFiles.BordersFolderName);
                if (!Directory.Exists(borders))
                    throw new DirectoryNotFoundException(LocalizedText.BordersError1);

                FileUtil.CopyDirectory(borders, Path.Join(ProgramTmpPath, PatcherFiles.BordersFolderName));
            }
            
            FileUtil.CopyDirectory(scriptsPath, Path.Join(ProgramTmpPath, "scripts"));
            scriptsPath = Path.Join(ProgramTmpPath, "scripts");
            
            ApplyOverrides(options.OverridePaths, scriptsPath);

            // preparations
            switch (_targetPlatform)
            {
                case GamePlatform.Droid:
                // determine source platform
                    SourcePlatform = GameLayout.DetectPlatform(gamePath)
                                     ?? throw new FileNotFoundException($"{LocalizedText.NoGameFiles} {gamePath}");
                    break;
                case GamePlatform.Switch:
                case GamePlatform.Ps4:
                case GamePlatform.Ps5:
                case GamePlatform.Xbox:
            // TODO: prompt the user to choose an nsz or somehow dump the game's RomFS here..?????
            // NOTE: maybe dealing with the rom would be better in the GUI installer?
                    break;
            }

            if (_targetPlatform != GamePlatform.Droid)
                GameFiles.RecoverInterruptedRuns(gamePath,
                    target => WriteLine($"{LocalizedText.RecoveredFile} {target}"));

            if (_filesToPatch.Count == 0)     // no --files: everything that is there
                _filesToPatch = [.. GameLayout.FindParts(gamePath, SourcePlatform)];
            if (_filesToPatch.Count == 0)
                throw new FileNotFoundException($"{LocalizedText.NoGameFiles} {gamePath}");
            VerifyPartsExist(gamePath);

            AndroidPackaging? android = null;
            if (_targetPlatform == GamePlatform.Droid)
            {
                // Everything that can go wrong with the tools or the output folder is found out now,
                // not after all chapters are patched.
                android = PrepareAndroidPackaging(outputPath);

                var packSize = EstimateAndroidSize(gamePath);
                EnsureFreeSpace(android.OutputDir, packSize);
                EnsureFreeSpace(ProgramTmpPath, packSize * 2);

                // copy the parts that are going to be packed to tmp
                var tmpGameDir = Path.Join(ProgramTmpPath, "tmpGame");
                WriteLine(LocalizedText.CopyingFiles1);
                CopyGameForPacking(gamePath, tmpGameDir);
                gamePath = tmpGameDir;
            }

            // append MoreSharedCodeChanges.txt to SharedCodeChanges if exists
            await MergeFragmentsAsync(scriptsPath, "SharedCodeChanges.txt", "MoreSharedCodeChanges.txt");

            pending = [.. _filesToPatch.Select(part => new PendingFile(DataFilePath(gamePath, part)))];
            PreflightFiles(pending, gamePath);

            foreach (var part in _filesToPatch)
            {
                var dataWin = DataFilePath(gamePath, part);
                await ApplyChapterPatch(dataWin, scriptsPath, GameParts.ScriptsFolder(part),
                                        dataWin + PatcherFiles.StagedExtension);
            }

            // don't overwrite the files until all others have been patched without issue
            CommitFiles(pending, _makeBackups && android is null);   // backups of a throwaway copy would be pointless

            // post-patch actions
            switch (_targetPlatform)
            {
                case GamePlatform.Droid:
                await PackageAndroidAsync(android!, gamePath);
                    break;
                case GamePlatform.Switch:
                case GamePlatform.Ps4:
                case GamePlatform.Ps5:
                case GamePlatform.Xbox:
                    // TODO: add logic to copy the LayeredFS mod???
                    break;
            }

            WriteLine("-----------------------------------");
            WriteLine(LocalizedText.PatchSuccess1);
            WriteLine(LocalizedText.PatchSuccess2);
            succeeded = true;

            if (options.LogPath is not null)
            {
                try
                {
                    string logText;
                    lock (OutputTextBuilder)
                        logText = OutputTextBuilder.ToString();     // a lock can't span an await, so take a snapshot

                    Directory.CreateDirectory(Path.GetDirectoryName(options.LogPath)!);
                    await File.WriteAllTextAsync(options.LogPath, logText, Encoding.UTF8);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    WriteLine($"{LocalizedText.ErrorLog2} \"{options.LogPath}\".");
                }
            }

            return PatcherExitCodes.Success;
        }
        catch (Exception ex)
        {
            // staged files must never stay behind next to the game's own
            foreach (var file in pending)
                TryDeleteFile(file.Staged);

            WriteLine("-----------------------------------");
            if (ex is ScriptException)
            {
                WriteLine(LocalizedText.ScriptError1);
                WriteLine(ex.Message);
            }
            else
            {
                WriteLine(LocalizedText.CriticalError1);
                WriteLine(ex.Message);

                if (ex.InnerException != null)
                {
                    WriteLine(LocalizedText.InnerException1);
                    WriteLine(ex.InnerException.Message);
                }
            }

            string failureLog;
            lock (OutputTextBuilder)
            {
                failureLog = ex is ScriptException
                    ? $"{ex.Message}\n\n\n{OutputTextBuilder}"
                    : $"{ex.Message}\n\n{ex}\n\n\n{OutputTextBuilder}";
            }

            _writeOutputToFile = false;

            var writtenTo = await WriteLogAsync(failureLog, options.LogPath, logDirectory);

            WriteLine("-----------------------------------");
            if (writtenTo is not null)
            {
                WriteLine($"{LocalizedText.ErrorLog1} \"{writtenTo}\".");
            }
            else
            {
                WriteLine(LocalizedText.ErrorLog3);

                if (!Console.IsInputRedirected)
                    Console.ReadKey();
            }

            if (options.KeepTemp)
                WriteLine($"{LocalizedText.TempKept} \"{ProgramTmpPath}\".");

            return PatcherExitCodes.Failure;
        }
        finally
        {
            if (quickEditDisabled)
                ConsoleQuickEditSwitcher.SwitchQuickMode(true);

            // Only a failed run with --keep-temp leaves anything behind. A cleanup problem is a warning:
            // by now the patch itself has either succeeded or failed on its own merits.
            if (succeeded || !options.KeepTemp)
                TryDeleteDirectory(ProgramTmpPath);
        }
    }

    public static void WriteLine(string? line = null, bool onlyToFile = false)
    {
        if (!onlyToFile)
            Console.WriteLine(line);

        if (_writeOutputToFile)
        {
            lock (OutputTextBuilder)
                OutputTextBuilder.AppendLine(line);
        }
    }

    // The failure log goes where --log says. Otherwise it goes into the game folder, and if that can't be
    // written to (read-only, no permission) into the temp folder. Returns where it ended up, or null.
    private static async Task<string?> WriteLogAsync(string logText, string? explicitPath, string gameFolder)
    {
        List<string> candidates = [];

        if (explicitPath is not null)
            candidates.Add(explicitPath);
        else if (!string.IsNullOrEmpty(gameFolder))
            candidates.Add(Path.Combine(gameFolder, PatcherFiles.LogFileName));

        candidates.Add(Path.Combine(Path.GetTempPath(), PatcherFiles.LogFileName));

        foreach (var candidate in candidates)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(candidate))!);
                await File.WriteAllTextAsync(candidate, logText, Encoding.UTF8);
                return candidate;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                WriteLine($"{LocalizedText.ErrorLog2} \"{candidate}\".");
            }
        }

        return null;
    }

    // Cleanup is best effort: nothing in here may turn a finished patch into a failed one.
    private static void TryDeleteDirectory(string path, bool silent = false)
    {
        try
        {
            FileUtil.DeleteDirectory(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!silent)
                WriteLine($"{LocalizedText.CleanupWarning} \"{path}\": {ex.Message}");
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // nothing more can be done about it
        }
    }

    // Free space of the volume the path is (or would be) on; null when the platform can't tell.
    private static long? GetAvailableSpace(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            while (!Directory.Exists(full))
            {
                var parent = Path.GetDirectoryName(full);
                if (parent is null)
                    return null;
                full = parent;
            }

            return new DriveInfo(OperatingSystem.IsWindows() ? Path.GetPathRoot(full)! : full).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;    // network shares and the like: better no check than a wrong one
        }
    }

    private static void EnsureFreeSpace(string path, long requiredBytes)
    {
        const long mb = 1024 * 1024;
        var needed = requiredBytes + requiredBytes / 10 + 64 * mb;      // some room for the unexpected

        if (GetAvailableSpace(path) is { } available && available < needed)
            throw new IOException(string.Format(LocalizedText.NotEnoughSpace, path, needed / mb, available / mb));
    }

    // On Windows a running game (or Steam) keeps its data file open, and the swap at the end would fail.
    // Finding out now costs a moment; finding out after the patch has run costs minutes.
    private static void EnsureNotLocked(string path)
    {
        if (!OperatingSystem.IsWindows())
            return;     // sharing violations are a Windows thing, advisory locks elsewhere only produce false alarms

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return;
            }
            catch (IOException) when (attempt < 3)
            {
                Thread.Sleep(500);      // a virus scanner may be looking at it right now
            }
            catch (IOException ex)
            {
                throw new IOException($"{LocalizedText.FileInUse} {path}", ex);
            }
        }
    }

    private static void PreflightFiles(List<PendingFile> files, string gamePath)
    {
        long total = 0;

        foreach (var file in files)
        {
            EnsureNotLocked(file.Target);
            total += new FileInfo(file.Target).Length;
        }

        EnsureFreeSpace(gamePath, total);   // the staged copies exist next to the originals until the swap
    }

    // The file swap itself is GameFiles.Commit; this words what it has to say.
    private static void CommitFiles(List<PendingFile> files, bool makeBackups)
    {
        WriteLine(LocalizedText.Committing);
        _committing = true;

        try
        {
            GameFiles.Commit(files, makeBackups, ReportProblem);
        }
        finally
        {
            _committing = false;
        }
    }

    private static void ReportProblem(GameFileProblem problem, string path, Exception? ex)
    {
        WriteLine(problem switch
        {
            GameFileProblem.ReadOnly => $"{LocalizedText.ReadonlyWarningFile} \"{Path.GetFileName(path)}\".",
            GameFileProblem.CommitFailed => LocalizedText.CommitFailed,
            GameFileProblem.RollbackFailed => $"{LocalizedText.RollbackFailed} \"{path}\": {ex?.Message}",
            GameFileProblem.BackupFailed => $"{LocalizedText.BackupWarning} \"{path}\": {ex?.Message}",
            _ => problem.ToString()
        });
    }

    private static bool ValidatePaths(string gamePath, string scriptsPath)
    {
        try
        {
            WriteLine(LocalizedText.ValidatePath1);
            WriteLine($"{LocalizedText.ValidatePath2} {gamePath}");
            WriteLine($"{LocalizedText.ValidatePath3} {scriptsPath}");

            if (!Directory.Exists(gamePath))
            {
                WriteLine(LocalizedText.ValidatePath4);
                return false;
            }

            if (!Directory.Exists(scriptsPath))
            {
                WriteLine(LocalizedText.ValidatePath5);
                return false;
            }

            if (!File.Exists(Path.Combine(gamePath, GameLayout.ExecutableName)) && SourcePlatform == GamePlatform.Windows)
            {
                WriteLine(LocalizedText.ValidatePath6);
                return false;
            }

            WriteLine(LocalizedText.ValidatePath7);
            return true;
        }
        catch (Exception ex)
        {
            WriteLine($"{LocalizedText.ValidatePath8} {ex.Message}");
            return false;
        }
    }
}
