using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using UndertaleModLib;
using UndertaleModLib.Project;
using UndertaleModLib.Scripting;

namespace DeltaPatcherCLI;

internal class Program
{
    private enum Platforms
    {
        Windows,
        Mac,
        Linux,
        Droid,
        Switch,
        Ps4,
        Ps5,
        Xbox
    }

    private class Platform {
        public static readonly ReadOnlyDictionary<Platforms, string> DataNames = new Dictionary<Platforms, string> {
            { Platforms.Windows, "data.win" },
            { Platforms.Mac, "game.ios" },
            { Platforms.Linux, "game.unx" },
            { Platforms.Droid, "game.droid" },
            { Platforms.Switch, "game.win" },
            { Platforms.Ps4, "game.win" },
            { Platforms.Ps5, "game.win" },
            { Platforms.Xbox, "game.win" }
        }.AsReadOnly();
        
        public static readonly ReadOnlyDictionary<Platforms, string> Suffixes = new Dictionary<Platforms, string> {
            { Platforms.Windows, "_windows" },
            { Platforms.Mac, "_mac" },
            { Platforms.Linux, "_linux" },
            { Platforms.Droid, "_windows" },
            { Platforms.Switch, "_switch" },
            { Platforms.Ps4, "_ps4" },
            { Platforms.Ps5, "_ps5" },
            { Platforms.Xbox, "_xbox" }
        }.AsReadOnly();

        
        public readonly Platforms Type;
        public Platform(Platforms type)     // explicitly state the platform
        {
            Type = type;
        }
        public Platform(string gamePath)        // detect the platform
        {
            var foundFileAtRoot = false;
            foreach (var (key, value) in DataNames) {
                if (!File.Exists(Path.Join(gamePath, value)))
                    continue;
                if (DataNames.Count(x => x.Value == value) > 1)
                {
                    foundFileAtRoot = true;
                    break;
                }
                Type = key;
                return;
            }

            // no data file at root
            if (!foundFileAtRoot) throw new FileNotFoundException($"No valid game files found at {gamePath}");
            
            // determine exact platform
            var dirs = Directory.GetDirectories(gamePath);
            foreach (var (key, value) in Suffixes) {
                if (dirs.FirstOrDefault(x => x.Split('_')[^1] == value[1..]) is null)
                    continue;
                Type = key;
                return;
            }
            
            // couldn't determine the platform
            throw new FileNotFoundException($"Couldn't determine game's platform at {gamePath}");
        }
        
        public string DataName => DataNames.TryGetValue(Type, out var result)
            ? result
            : throw new InvalidOperationException("No DataName associated with platform!");
        
        
        public string Suffix => Suffixes.TryGetValue(Type, out var result) 
            ? result
            : throw new InvalidOperationException("No directory suffix associated with platform!");

        public bool? AddBorders => Type switch
        {
            Platforms.Droid => true,    // force borders
            Platforms.Switch or Platforms.Ps4 or Platforms.Ps5 or Platforms.Xbox => false,  // already has borders
            _ => null   // user decides
        };
    }

    // One data file that is being replaced. The new content is staged next to it as ".tmp"; while the
    // files are swapped the original waits as ".old", so a failure half way can be rolled back.
    private sealed class PendingFile(string target)
    {
        public string Target { get; } = target;
        public string Staged => Target + ".tmp";
        public string Old => Target + ".old";
        public bool OriginalMoved { get; set; }
        public bool PatchedInPlace { get; set; }
    }

    private sealed record AndroidPackaging(string ApktoolPath, string OutputDir, string Yml, string Manifest);

    private const int ExitSuccess = 0;
    private const int ExitBadArguments = 1;
    private const int ExitFailure = 2;

    private const string TmpDirPrefix = "DeltaPatcher-";
    private const string DefaultLogName = "deltapatcher-log.txt";
    private static readonly TimeSpan StaleTmpAge = TimeSpan.FromHours(24);
    private static readonly TimeSpan JavaCheckTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ApktoolTimeout = TimeSpan.FromMinutes(20);
    
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    // One folder per run, so two patchers (or a leftover of a killed one) never trip over each other.
    public static readonly string ProgramTmpPath = Path.Join(Path.GetTempPath(), TmpDirPrefix + Guid.NewGuid().ToString("N"));

    // Message boxes only when a person is at this console; see ScriptGlobals.ShowMessage.
    internal static bool UseNativeDialogs => OperatingSystem.IsWindows() && !Console.IsOutputRedirected;

    private static ScriptOptions _scriptOptions;
    private static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    private static readonly StringBuilder OutputTextBuilder = new();
    private static bool _writeOutputToFile = true;
    private static Platform _targetPlatform = new(Platforms.Windows);
    private static Platform SourcePlatform { get => field ?? _targetPlatform; set; }
    private static bool _makeBackups;
    private static bool _addBorders;
    private static bool _scriptApiPinned;
    private static volatile bool _committing;
    private static OrderedDictionary<string, string> _filesToPatch;      // key: chapter name, value: path to folder the data file is in relative to gamePath (without the platform suffix)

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

        SweepStaleTempDirectories();

        var gamePath = "";
        var logDirectory = "";      // where the failure log goes unless --log says otherwise
        var scriptsPath = "";
        string outputPath = null;
        string logPath = null;
        var keepTemp = false;
        var quickEditDisabled = false;
        var succeeded = false;
        List<string> overridePaths = null;
        List<PendingFile> pending = [];     // filled before the first byte is patched, so the catch block can clean up

        try
        {
            WriteLine(LocalizedText.Welcome1);
            WriteLine(string.Format(LocalizedText.Version1, Version));
            WriteLine(LocalizedText.DevelopedBy1);
            WriteLine("-----------------------------------");

            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--help":
                        WriteUsage();
                        return ExitSuccess;
                    case "--game" when i + 1 < args.Length:
                        gamePath = args[++i];
                        // fix Mac paths
                        if (Directory.Exists(Path.Join(gamePath, "DELTARUNE.app")))
                            gamePath = Path.Join(gamePath, "DELTARUNE.app");
                        if (Path.GetExtension(gamePath)?.ToLowerInvariant() == ".app")
                            gamePath = Path.Combine(gamePath, "Contents", "Resources");
                        else if (File.Exists(Path.Join(gamePath, "assets", "game.unx")))
                            // just an assumption based on the linux undertale build's structure
                            gamePath = Path.Join(gamePath, "assets");
                        break;
                    case "--scripts" when i + 1 < args.Length:
                        scriptsPath = args[++i];
                        break;
                    case "--output" or "--out" or "-o" when i + 1 < args.Length:
                        outputPath = args[++i];
                        break;
                    case "--log" when i + 1 < args.Length:
                        logPath = Path.GetFullPath(args[++i]);
                        break;
                    case "--keep-temp":
                        keepTemp = true;
                        break;
                    case "--mac":
                    case "--osx":
                    case "--macos":
                    case "--macosx":
                        _targetPlatform = new Platform(Platforms.Mac);
                        break;
                    case "--linux":
                        _targetPlatform = new Platform(Platforms.Linux);
                        break;
                    case "--droid":
                    case "--android":
                    case "--quick":
                    case "--quicktale":
                    case "--deltaquick":
                        _targetPlatform = new Platform(Platforms.Droid);
                        break;
                    case "--switch":
                    case "--switch2": // maybe the two switch platforms needs to be separate?
                        _targetPlatform = new Platform(Platforms.Switch);
                        break;
                    case "--ps4":
                        _targetPlatform = new Platform(Platforms.Ps4);
                        break;
                    case "--ps5":
                        _targetPlatform = new Platform(Platforms.Ps5);
                        break;
                    case "--xbox":
                        _targetPlatform = new Platform(Platforms.Xbox);
                        break;
                    case "--make-backups":
                        _makeBackups = true;
                        break;
                    case "--override" when i + 1 < args.Length:
                        overridePaths ??= [];
                        overridePaths.Add(args[++i]);
                        break;
                    case "--files" when i + 1 < args.Length:
                        _filesToPatch = ParseParts(args[++i]);
                        if (_filesToPatch.Count == 0)
                        {
                            WriteLine(LocalizedText.NoValidParts);
                            return ExitBadArguments;
                        }
                        break;
                    case "--borders":
                        _addBorders = true;
                        // needs to be next to scripts folder
                        if (i + 1 < args.Length && Directory.Exists(args[i + 1]))
                            CopyDirectory(args[++i], Path.Join(ProgramTmpPath, "borders"));
                        break;
                    default:
                        WriteLine("\"" + args[i] + "\"" + LocalizedText.UnknowArgument);
                        return ExitBadArguments;
                }
            }

            outputPath ??= gamePath;
            logDirectory = gamePath;    // the game folder as the user gave it, not the temporary copy Android builds work on

            if (string.IsNullOrEmpty(gamePath) || string.IsNullOrEmpty(scriptsPath))
            {
                WriteUsage();
                return args.Length == 0 ? ExitSuccess : ExitBadArguments;
            }

            if (!ValidatePaths(gamePath, scriptsPath))
            {
                WriteLine(LocalizedText.PathError1);
                return ExitBadArguments;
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

            if (_targetPlatform.AddBorders.HasValue)
                _addBorders = _targetPlatform.AddBorders.Value;
            
            if (_addBorders && !Directory.Exists(Path.Join(ProgramTmpPath, "borders")))
            {
                if (Directory.Exists(Path.Join(scriptsPath, "..", "borders")))
                    CopyDirectory(Path.Join(scriptsPath, "..", "borders"), Path.Join(ProgramTmpPath, "borders"));
                else
                    throw new DirectoryNotFoundException(LocalizedText.BordersError1);
            }
            
            CopyDirectory(scriptsPath, Path.Join(ProgramTmpPath, "scripts"));
            scriptsPath = Path.Join(ProgramTmpPath, "scripts");
            
            if (overridePaths is not null)
                ApplyOverrides(overridePaths, scriptsPath);

            // preparations
            AndroidPackaging android = null;
            switch (_targetPlatform.Type)
            {
                case Platforms.Droid:
                    // determine source platform
                    SourcePlatform = new Platform(gamePath);
                    break;
                case Platforms.Switch:
                case Platforms.Ps4:
                case Platforms.Ps5:
                case Platforms.Xbox:
                    // TODO: prompt the user to choose an nsz or somehow dump the game's RomFS here..?????
                    // NOTE: maybe dealing with the rom would be better in the GUI installer?
                    break;
            }

            if (_targetPlatform.Type != Platforms.Droid)
                RecoverInterruptedRuns(gamePath);

            _filesToPatch ??= FindPresentChapters(gamePath);
            if (_filesToPatch.Count == 0)
                throw new FileNotFoundException($"No valid game files found at {gamePath}");
            VerifyPartsExist(gamePath);
            
            if (_targetPlatform.Type == Platforms.Droid)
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

            pending = [.. _filesToPatch.Values.Select(folder => new PendingFile(DataFilePath(gamePath, folder)))];
            PreflightFiles(pending, gamePath);

            foreach (var (chapter, folder) in _filesToPatch)
            {
                var dataWin = DataFilePath(gamePath, folder);
                await ApplyChapterPatch(dataWin, scriptsPath, chapter, dataWin + ".tmp");
            }

            // don't overwrite the files until all others have been patched without issue
            CommitFiles(pending, _makeBackups && android is null);   // backups of a throwaway copy would be pointless

            // post-patch actions
            switch (_targetPlatform.Type)
            {
                case Platforms.Droid:
                    await PackageAndroidAsync(android, gamePath);
                    break;
                case Platforms.Switch:
                case Platforms.Ps4:
                case Platforms.Ps5:
                case Platforms.Xbox:
                    // TODO: add logic to copy the LayeredFS mod???
                    break;
            }

            WriteLine("-----------------------------------");
            WriteLine(LocalizedText.PatchSuccess1);
            WriteLine(LocalizedText.PatchSuccess2);
            succeeded = true;

            if (logPath is not null)
            {
                try {
                    string logText;
                    lock (OutputTextBuilder)
                        logText = OutputTextBuilder.ToString();     // a lock can't span an await, so take a snapshot

                    Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
                    await File.WriteAllTextAsync(logPath, logText, Encoding.UTF8);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    WriteLine($"{LocalizedText.ErrorLog2} \"{logPath}\".");
                }
            }

            return ExitSuccess;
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

            string logText;
            lock (OutputTextBuilder) {
                logText = ex is ScriptException
                    ? $"{ex.Message}\n\n\n{OutputTextBuilder}"
                    : $"{ex}\n\n\n{OutputTextBuilder}";
            }

            _writeOutputToFile = false;

            var writtenTo = await WriteLogAsync(logText, logPath, logDirectory);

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

            if (keepTemp)
                WriteLine($"{LocalizedText.TempKept} \"{ProgramTmpPath}\".");

            return ExitFailure;
        }
        finally
        {
            if (quickEditDisabled)
                ConsoleQuickEditSwitcher.SwitchQuickMode(true);

            // Only a failed run with --keep-temp leaves anything behind. A cleanup problem is a warning:
            // by now the patch itself has either succeeded or failed on its own merits.
            if (succeeded || !keepTemp)
                TryDeleteDirectory(ProgramTmpPath);
        }
    }

    private static void WriteUsage()
    {
        WriteLine(LocalizedText.Usage1);
        WriteLine(LocalizedText.Usage2);
        WriteLine();
        WriteLine(LocalizedText.Usage4);
        WriteLine();
        WriteLine(LocalizedText.Usage3);

        WriteLine(OperatingSystem.IsWindows()
            ? "DeltaPatcherCLI.exe --game \"C:\\Games\\DELTARUNE\" --scripts \"C:\\Temp\\scripts\""
            : "DeltaPatcherCLI --game \"/home/User/Games/DELTARUNE\" --scripts \"/home/User/Temp/scripts\"");
    }

    // "menu,ch1,chapter5" -> Menu, Chapter1, Chapter5. Unknown names are reported and skipped.
    private static OrderedDictionary<string, string> ParseParts(string list)
    {
        var parts = new OrderedDictionary<string, string>();

        foreach (var entry in list.Split(','))
        {
            var lower = entry.ToLowerInvariant().Trim();
            if (lower.Length == 0)
                continue;

            if (lower is "menu" or "chapter_select" or "selector")
            {
                parts.TryAdd("Menu", "");
                continue;
            }

            var number = lower.StartsWith("chapter") ? lower["chapter".Length..]
                       : lower.StartsWith("ch") ? lower["ch".Length..]
                       : "";

            if (number.Length == 1 && char.IsAsciiDigit(number[0]))
            {
                if (number[0] == '0')
                    parts.TryAdd("Menu", "");
                else
                    parts.TryAdd($"Chapter{number[0]}", $"chapter{number[0]}");
            }
            else
            {
                WriteLine($"{LocalizedText.UnknownPart} {entry.Trim()}");
            }
        }

        return parts;
    }

    private static OrderedDictionary<string, string> FindPresentChapters(string gamePath)
    {
        var output = new OrderedDictionary<string, string>();
        if (File.Exists(Path.Join(gamePath, SourcePlatform.DataName)))
            output.TryAdd("Menu", "");

        var suffix = SourcePlatform.Suffix;
        // directory order is up to the file system, so sort it: same input, same log, same pack order
        foreach (var dir in Directory.GetDirectories(gamePath, "chapter?" + suffix).Order(StringComparer.Ordinal))
        {
            if (!File.Exists(Path.Join(dir, SourcePlatform.DataName)))
                continue;

            var folderName = Path.GetFileName(dir)[..^suffix.Length];
            var digit = folderName[^1];
            if (digit is >= '1' and <= '9')
                output.TryAdd($"Chapter{digit}", folderName);
        }

        return output;
    }
    
    private static string DataFilePath(string gamePath, string folder) =>
        folder == ""
            ? Path.Combine(gamePath, SourcePlatform.DataName)
            : Path.Combine(gamePath, folder + SourcePlatform.Suffix, SourcePlatform.DataName);

    // Fail before anything is copied or patched if a requested part isn't in the game folder.
    private static void VerifyPartsExist(string gamePath)
    {
        foreach (var folder in _filesToPatch.Values)
        {
            var dataWin = DataFilePath(gamePath, folder);
            if (!File.Exists(dataWin))
                throw new FileNotFoundException($"{LocalizedText.ApplyPatch4} {dataWin}");
        }
    }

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
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        Process process;
        try
        {
            process = Process.Start(startInfo)
                      ?? throw new InvalidOperationException($"\"{fileName}\" could not be started.");
        }
        catch (Win32Exception ex)
        {
            // typically: the program isn't installed or isn't in PATH
            throw new InvalidOperationException($"\"{fileName}\" could not be started: {ex.Message}", ex);
        }

        using (process)
        {
            // Read both streams while the program runs: a pipe nobody reads blocks it forever.
            // The two handlers run on different threads, hence the lock around the shared log.
            var sync = new object();
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                    lock (sync)
                        WriteLine(e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                    lock (sync)
                        WriteLine(e.Data);
            };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            if (!process.WaitForExit(timeout))
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { } // finished in the meantime

                process.WaitForExit();
                throw new TimeoutException(string.Format(LocalizedText.CommandTimedOut, fileName));
            }

            process.WaitForExit();   // also waits until both streams are fully read

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"\"{fileName}\" failed with exit code {process.ExitCode}.");
        }
    }

    public static void WriteLine(string line = null, bool onlyToFile = false)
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
    private static async Task<string> WriteLogAsync(string logText, string explicitPath, string gameFolder)
    {
        List<string> candidates = [];

        if (explicitPath is not null)
            candidates.Add(explicitPath);
        else if (!string.IsNullOrEmpty(gameFolder))
            candidates.Add(Path.Combine(gameFolder, DefaultLogName));

        candidates.Add(Path.Combine(Path.GetTempPath(), DefaultLogName));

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

    private static void RemoveReadOnlyAttr(string path, bool isDirectory = false)
    {
        if (!isDirectory)
        {
            try
            {
                FileInfo fileInfo = new(path);
                if (!fileInfo.Exists)
                    return;

                if (fileInfo.IsReadOnly)
                    fileInfo.IsReadOnly = false;
            }
            catch
            {
                WriteLine($"{LocalizedText.ReadonlyWarningFile} \"{Path.GetFileName(path)}\".");
            }

            return;
        }

        try
        {
            DirectoryInfo dirInfo = new(path);
            if (!dirInfo.Exists)
                return;

            if (dirInfo.Attributes.HasFlag(FileAttributes.ReadOnly))
                dirInfo.Attributes &= ~FileAttributes.ReadOnly;

            foreach (var file in dirInfo.GetFiles("*", SearchOption.AllDirectories))
            {
                if (file.IsReadOnly)
                    file.IsReadOnly = false;
            }
        }
        catch
        {
            WriteLine($"{LocalizedText.ReadonlyWarningDir} \"{Path.GetDirectoryName(path)}\".");
        }
    }
    public static void FileCopyNoReadOnly(string sourceFileName, string destFileName, bool overwrite = false)
    {
        RemoveReadOnlyAttr(destFileName);
        File.Copy(sourceFileName, destFileName, overwrite);
    }
    public static FileStream FileCreateNoReadOnly(string filePath)
    {
        RemoveReadOnlyAttr(filePath);
        return File.Create(filePath);
    }
    public static void DeleteDirectoryNoReadOnly(string dirPath, bool recursive = false)
    {
        if (!Directory.Exists(dirPath))
            return;
        RemoveReadOnlyAttr(dirPath, isDirectory: true);
        Directory.Delete(dirPath, recursive);
    }

    // Cleanup is best effort: nothing in here may turn a finished patch into a failed one.
    private static void TryDeleteDirectory(string path, bool silent = false)
    {
        try
        {
            DeleteDirectoryNoReadOnly(path, true);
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

    // Temp folders of runs that were killed (the GUI's cancel, a crash, a power cut) are never cleaned by
    // their owner. This picks up everything older than a day, including the fixed folder old versions used.
    private static void SweepStaleTempDirectories()
    {
        try
        {
            var cutoff = DateTime.UtcNow - StaleTmpAge;

            foreach (var dir in Directory.EnumerateDirectories(Path.GetTempPath(), "DeltaPatcher*"))
            {
                var name = Path.GetFileName(dir);
                if (name != "DeltaPatcher" && !name.StartsWith(TmpDirPrefix, StringComparison.Ordinal))
                    continue;

                if (PathComparer.Equals(dir, ProgramTmpPath) || Directory.GetLastWriteTimeUtc(dir) >= cutoff)
                    continue;

                TryDeleteDirectory(dir, silent: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // the sweep is a courtesy
        }
    }

    public static void CopyDirectory(string sourceDir, string destDir, string[] excludedPaths = null)
    {
        excludedPaths ??= [];
        Directory.CreateDirectory(destDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            if (excludedPaths.Contains(file, PathComparer))
                continue;

            var destFile = Path.Combine(destDir, Path.GetFileName(file));
            FileCopyNoReadOnly(file, destFile, overwrite: true);
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            if (excludedPaths.Contains(dir, PathComparer))
                continue;

            var destSubDir = Path.Combine(destDir, Path.GetFileName(dir));
            CopyDirectory(dir, destSubDir, excludedPaths);
        }
    }

    private static long GetDirectorySize(string path, string skipTopLevelDirectory = null)
    {
        long size = 0;

        foreach (var file in Directory.EnumerateFiles(path))
            size += new FileInfo(file).Length;

        foreach (var dir in Directory.EnumerateDirectories(path))
        {
            if (skipTopLevelDirectory is not null && PathComparer.Equals(Path.GetFileName(dir), skipTopLevelDirectory))
                continue;

            size += GetDirectorySize(dir);
        }

        return size;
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

    // If a run died between "original moved away" and "new file moved in", the game has no data file at all.
    // The original is still there as ".old": put it back before anything else looks at the folder.
    private static void RecoverInterruptedRuns(string gamePath)
    {
        List<string> folders = [gamePath];

        try
        {
            folders.AddRange(Directory.GetDirectories(gamePath, "chapter?_*"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // the chapter folders are optional
        }

        foreach (var folder in folders)
        {
            foreach (var name in Platform.DataNames.Values!.Distinct())
            {
                var target = Path.Combine(folder, name);
                var old = target + ".old";

                if (File.Exists(old) && !File.Exists(target))
                {
                    File.Move(old, target);
                    WriteLine($"{LocalizedText.RecoveredFile} {target}");
                }
            }
        }
    }

    // Swaps the staged files in. Either all of them end up in place or none does: when one step fails,
    // everything done so far is undone, and the exception goes on to the caller.
    private static void CommitFiles(List<PendingFile> files, bool makeBackups)
    {
        WriteLine(LocalizedText.Committing);
        _committing = true;

        try
        {
            try
            {
                foreach (var file in files)
                {
                    RemoveReadOnlyAttr(file.Target);

                    File.Move(file.Target, file.Old, overwrite: true);
                    file.OriginalMoved = true;

                    File.Move(file.Staged, file.Target);
                    file.PatchedInPlace = true;
                }
            }
            catch
            {
                WriteLine(LocalizedText.CommitFailed);
                RollBack(files);
                throw;
            }

            // Point of no return: the patch is in place. What is left only decides what happens to the originals.
            foreach (var file in files)
            {
                try
                {
                    if (makeBackups)
                        File.Move(file.Old, file.Target + ".bak", overwrite: true);
                    else
                        File.Delete(file.Old);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    WriteLine($"{LocalizedText.BackupWarning} \"{file.Target}\": {ex.Message}");
                }
            }
        }
        finally
        {
            _committing = false;
        }
    }

    private static void RollBack(List<PendingFile> files)
    {
        for (var i = files.Count - 1; i >= 0; i--)
        {
            var file = files[i];
            if (!file.OriginalMoved)
                continue;

            try
            {
                if (file.PatchedInPlace && File.Exists(file.Target))
                    File.Delete(file.Target);

                File.Move(file.Old, file.Target, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The original is still next to it as ".old", so nothing is lost; say where it is.
                WriteLine($"{LocalizedText.RollbackFailed} \"{file.Old}\": {ex.Message}");
            }
        }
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

            if (!File.Exists(Path.Combine(gamePath, "DELTARUNE.exe")) && SourcePlatform.DataName == "data.win")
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

    // Name for a "More..." fragment that doesn't collide with one that is already there:
    // MoreCodeChanges.txt, then MoreMoreCodeChanges.txt, and so on.
    private static string FindFreeName(string directory, string fileName)
    {
        while (File.Exists(Path.Join(directory, fileName)))
            fileName = "More" + fileName;

        return fileName;
    }

    // Appends MoreX.txt, MoreMoreX.txt, ... (in that order) to X.txt in the directory, whichever of them exist.
    private static async Task MergeFragmentsAsync(string directory, string targetName, string firstFragmentName)
    {
        var targetPath = Path.Join(directory, targetName);
        var fragmentName = firstFragmentName;

        while (File.Exists(Path.Join(directory, fragmentName)))
        {
            var fragment = await File.ReadAllTextAsync(Path.Join(directory, fragmentName));
            var existing = File.Exists(targetPath) ? await File.ReadAllTextAsync(targetPath) + "\n\n" : "";
            await File.WriteAllTextAsync(targetPath, existing + fragment);
            fragmentName = "More" + fragmentName;
        }
    }

    // Lays the override folders over the scripts. Their "More...CodeChanges.txt" files are not copied over
    // the ones already there but get a free name, so ApplyChapterPatch and the shared merge append them.
    private static void ApplyOverrides(IEnumerable<string> overridePaths, string scriptsPath)
    {
        foreach (var overridePath in overridePaths)
        {
            List<string> excludedPaths = [];

            var sharedFragment = Path.Join(overridePath, "MoreSharedCodeChanges.txt");
            if (File.Exists(sharedFragment))
            {
                excludedPaths.Add(sharedFragment);
                FileCopyNoReadOnly(sharedFragment,
                    Path.Join(scriptsPath, FindFreeName(scriptsPath, "MoreSharedCodeChanges.txt")));
            }

            foreach (var dir in Directory.GetDirectories(overridePath))
            {
                var fragment = Path.Join(dir, "MoreCodeChanges.txt");
                if (!File.Exists(fragment))
                    continue;

                // the override may bring a chapter folder the scripts don't have yet
                var targetDir = Path.Join(scriptsPath, new DirectoryInfo(dir).Name);
                Directory.CreateDirectory(targetDir);

                excludedPaths.Add(fragment);
                FileCopyNoReadOnly(fragment, Path.Join(targetDir, FindFreeName(targetDir, "MoreCodeChanges.txt")));
            }

            CopyDirectory(overridePath, scriptsPath, [.. excludedPaths]);
        }
    }

    #region Android
    private static AndroidPackaging PrepareAndroidPackaging(string outputPath)
    {
        // Fail now rather than after all chapters are patched; also logs the Java version.
        RunCommand(JavaCheckTimeout, "java", "-version");

        var apktoolPath = Path.Join(Path.GetDirectoryName(Environment.ProcessPath), "apktool.jar");

        if (!File.Exists(apktoolPath))
            throw new FileNotFoundException(LocalizedText.ApkToolMissing);

        var outputDir = Path.Join(outputPath, "packs");
        Directory.CreateDirectory(outputDir);

        return new AndroidPackaging(apktoolPath, outputDir,
            ReadEmbeddedText("apktool.yml"), ReadEmbeddedText("AndroidManifest.xml"));
    }

    // Only what ends up in a pack: the data file of the menu and the chapter folders without their videos.
    private static long EstimateAndroidSize(string gamePath)
    {
        long total = 0;

        foreach (var folder in _filesToPatch.Values)
        {
            total += folder == ""
                ? new FileInfo(Path.Join(gamePath, SourcePlatform.DataName)).Length
                : GetDirectorySize(Path.Join(gamePath, folder + SourcePlatform.Suffix), "vid");
        }

        return total;
    }

    private static void CopyGameForPacking(string gamePath, string tmpGameDir)
    {
        Directory.CreateDirectory(tmpGameDir);

        foreach (var folder in _filesToPatch.Values)
        {
            if (folder == "")
            {
                FileCopyNoReadOnly(Path.Join(gamePath, SourcePlatform.DataName),
                    Path.Join(tmpGameDir, SourcePlatform.DataName), overwrite: true);
                continue;
            }

            var chapterDir = folder + SourcePlatform.Suffix;
            var source = Path.Join(gamePath, chapterDir);

            // videos aren't part of the packs, so they aren't copied at all
            CopyDirectory(source, Path.Join(tmpGameDir, chapterDir), [Path.Join(source, "vid")]);
        }
    }

    private static async Task PackageAndroidAsync(AndroidPackaging android, string gamePath)
    {
        WriteLine("\n-----------------------------------");
        WriteLine(LocalizedText.PackagingPacks1);

        foreach (var (chapter, value) in _filesToPatch)
        {
            var fileName = chapter == "Menu" ? "selector" : value + _targetPlatform.Suffix;
            WriteLine($"- {fileName}.pack");

            var chWorkDir = Path.Join(ProgramTmpPath, fileName);    // work dir for the current pack
            var chAssetsDir = Path.Join(chWorkDir, "assets");       // assets dir in work dir
            var dataPath = Path.Join(chAssetsDir, _targetPlatform.DataName);
            Directory.CreateDirectory(chWorkDir);

            if (chapter == "Menu")
            {
                Directory.CreateDirectory(chAssetsDir);
                File.Move(Path.Join(gamePath, SourcePlatform.DataName), dataPath);
            }
            else
            {
                Directory.Move(Path.Join(gamePath, value + SourcePlatform.Suffix), chAssetsDir);
                File.Move(Path.Join(chAssetsDir, SourcePlatform.DataName),
                    Path.Join(chAssetsDir, _targetPlatform.DataName));
            }

            foreach (var bak in Directory.GetFiles(chAssetsDir, "*.bak"))
                File.Delete(bak);

            await File.WriteAllTextAsync(Path.Join(chWorkDir, "apktool.yml"),
                android.Yml + "\napkFileName: " + fileName + ".pack");
            await File.WriteAllTextAsync(Path.Join(chWorkDir, "AndroidManifest.xml"),
                chapter == "Menu" && _filesToPatch.Count > 1
                    ? android.Manifest.Replace("android:largeHeap=\"true\"", "")
                    : android.Manifest);
            RunCommand(ApktoolTimeout, "java", "-jar", android.ApktoolPath, "b", chWorkDir,
                "-o", $"{Path.Join(android.OutputDir, fileName)}.pack");
            WriteLine(LocalizedText.Done1);
            DeleteDirectoryNoReadOnly(chWorkDir, true);
        }
    }
    #endregion

    #region Patching
    // The scripts reach the members of ScriptGlobals only through reflection, which the trimmer can't see.
    // Touching every member once, in plain code, keeps them in the published build.
    private static void KeepScriptApiReachable(ScriptGlobals globals)
    {
        _ = globals.Data;
        _ = globals.FilePath;
        _ = globals.ScriptPath;
        _ = globals.ExePath;
        _ = globals.PreChosenDirectory;
        _ = globals.Project;
        globals.ScriptMessage(null, true);
        globals.ScriptWarning(null, true);
        globals.ScriptError(null, true);
        globals.MainThreadAction(() => { });
        globals.SetProgressBar(null, null, -1, -1);
        globals.UpdateProgressValue(-1);
        globals.IncrementProgress();
        globals.GetProgress();
        globals.ShowMessage(null, true);
        globals.ShowWarning(null, true);
        globals.EnsureDataLoaded();
        globals.ScriptQuestion(null);
        globals.PromptChooseDirectory();
        _ = new ScriptGlobals.ScriptException("abc");
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ScriptGlobals))]
    private static async Task ApplyChapterPatch(string dataWinPath, string scriptsPath, string chapter, string outputFile = null)
    {
        UndertaleData data = null;

        try
        {
            var scriptsJson = Path.Combine(scriptsPath, chapter, "scripts.json");
            var scriptList = File.Exists(scriptsJson)
                ? JsonSerializer.Deserialize(await File.ReadAllTextAsync(scriptsJson), ScriptListContext.Default.ListString) ?? []
                : [Path.Join(chapter, "Fix")];   // fallback

            WriteLine();
            WriteLine($"===== {LocalizedText.ApplyPatch1} {chapter.ToUpperInvariant()} =====");
            WriteLine($"{LocalizedText.ApplyPatch2} {dataWinPath}");

            if (_addBorders && File.Exists(Path.Combine(scriptsPath, chapter, "borders.csx")))
                scriptList.Insert(0, Path.Combine(chapter, "borders"));

            if (!File.Exists(dataWinPath))
                throw new FileNotFoundException($"{LocalizedText.ApplyPatch4} {dataWinPath}");
            
            WriteLine(LocalizedText.ApplyPatch6);
            await using (var fileStream = File.OpenRead(dataWinPath))
            {
                data = UndertaleIO.Read(fileStream);
            }
            WriteLine(LocalizedText.ApplyPatch7);
            
            // append MoreCodeChanges.txt to CodeChanges if exists
            await MergeFragmentsAsync(Path.Join(scriptsPath, chapter), "CodeChanges.txt", "MoreCodeChanges.txt");

            foreach (var scriptName in scriptList)
            {
                var scriptPath = Path.Join(scriptsPath, scriptName + ".csx");
                WriteLine($"{LocalizedText.ApplyPatch3} {scriptPath}");

                if (!File.Exists(scriptPath))
                    throw new FileNotFoundException($"{LocalizedText.ApplyPatch5} {scriptPath}");
                
                var script = await File.ReadAllTextAsync(scriptPath);
                ScriptGlobals scriptGlobals = new()
                {
                    Data = data,
                    FilePath = dataWinPath,
                    ScriptPath = scriptPath,
                    ExePath = Path.Join(ProgramTmpPath, chapter, scriptName),
                    PreChosenDirectory = Path.Join(scriptsPath, chapter, scriptName + "_import")
                };

                if (!_scriptApiPinned)
                {
                    KeepScriptApiReachable(scriptGlobals);
                    _scriptApiPinned = true;
                }

                SourceFileResolver srcResolver = new(searchPaths: ImmutableArray<string>.Empty,
                                                     baseDirectory: Path.GetDirectoryName(Path.GetFullPath(scriptPath)));
                await CSharpScript.RunAsync(script, _scriptOptions.WithSourceResolver(srcResolver), globals: scriptGlobals);

                scriptGlobals.Data = null;
            }
            
            WriteLine(LocalizedText.ApplyPatch8);
            await using (var fileStream = FileCreateNoReadOnly(outputFile ?? dataWinPath))
            {
                UndertaleIO.Write(fileStream, data);
            }

            WriteLine($"- {chapter} {LocalizedText.ApplyPatch9}");
        }
        catch (Exception ex)
        {
            WriteLine($"{LocalizedText.ApplyPatchError1} {chapter}:");
            WriteLine(ex.Message);

            if (ex.InnerException != null)
            {
                WriteLine(LocalizedText.InnerException1);
                WriteLine(ex.InnerException.Message);
            }

            throw;
        }
        finally
        {
            data?.Dispose();
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
    #endregion
}

public class ScriptGlobals
{
    public class ScriptException : UndertaleModLib.Scripting.ScriptException
    {
        public ScriptException() : base() { }
        public ScriptException(string msg) : base(msg) { }
    }

    public UndertaleData Data { get; set; }
    public string FilePath { get; set; }
    public string ScriptPath { get; set; }
    public string ExePath { get; set; }                     // set what path the script should treat as the "ExePath"

    public Action<Action> MainThreadAction => static (f) => f();

    public void EnsureDataLoaded()
    {
        if (Data is null) throw new ScriptException("No data file is currently loaded!");
    }
    
    public ProjectContext Project => null;

    public bool ScriptQuestion(string message) => true;     // always answer yes to proceed with the script

    public string PreChosenDirectory { get; set; }          // pre-set a directory in case the script asks for one
    public string PromptChooseDirectory() => string.IsNullOrWhiteSpace(PreChosenDirectory) ? null : PreChosenDirectory;

    public void ScriptMessage(string message, bool dummy = false)
    {
        if (!dummy)
            Program.WriteLine(message);
    }
    public void ScriptWarning(string message, bool dummy = false)
    {
        if (!dummy)
            Program.WriteLine($"[{LocalizedText.Warning1}] {message}");
    }
    public void ScriptError(string message, bool dummy = false)
    {
        if (!dummy)
        {
            var text = $"[{LocalizedText.Error1}] {message}";
            Program.WriteLine(text, onlyToFile: true);

            Console.Error.WriteLine(text);
        }
    }

    public void SetProgressBar(string message, string status, double currentValue, double maxValue) { }
    public void UpdateProgressValue(double currentValue) { }
    public void IncrementProgress() { }
    public int GetProgress() => -1;

    // A message box only makes sense when somebody is looking at this console. When the output is
    // redirected (the installer runs the patcher that way) nobody would see it, and the patch would
    // wait for a click forever, so the text goes to the log instead.
    public void ShowMessage(string message, bool dummy = false)
    {
        if (dummy)
            return;

        if (Program.UseNativeDialogs && OperatingSystem.IsWindows())
            Win32API.ShowMessage(message);
        else
            Program.WriteLine($"{LocalizedText.ScriptMessage1} {message}");
    }
    public void ShowWarning(string message, bool dummy = false)
    {
        if (dummy)
            return;

        if (Program.UseNativeDialogs && OperatingSystem.IsWindows())
            Win32API.ShowWarning(message);
        else
            Program.WriteLine($"{LocalizedText.ScriptWarning1} {message}");
    }
}
