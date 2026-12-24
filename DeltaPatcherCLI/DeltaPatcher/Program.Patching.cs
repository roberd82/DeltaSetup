using System.Collections.Immutable;
using System.Runtime;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using UndertaleModLib;
using DeltaSetup.Shared;

namespace DeltaPatcherCLI;

internal partial class Program
{
    private static string DataFilePath(string gamePath, int part) =>
        GameLayout.DataFilePath(gamePath, SourcePlatform, part);

    // Fail before anything is copied or patched if a requested part isn't in the game folder.
    private static void VerifyPartsExist(string gamePath)
    {
        foreach (var part in _filesToPatch)
        {
            var dataWin = DataFilePath(gamePath, part);
            if (!File.Exists(dataWin))
                throw new FileNotFoundException($"{LocalizedText.ApplyPatch4} {dataWin}");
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
                FileUtil.CopyFile(sharedFragment,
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
                FileUtil.CopyFile(fragment, Path.Join(targetDir, FindFreeName(targetDir, "MoreCodeChanges.txt")));
            }

            FileUtil.CopyDirectory(overridePath, scriptsPath, [.. excludedPaths]);
        }
    }

    private static async Task ApplyChapterPatch(string dataWinPath, string scriptsPath, string chapter, string? outputFile = null)
    {
        UndertaleData? data = null;

        try
        {
            var scriptsJson = Path.Combine(scriptsPath, chapter, "scripts.json");
            var scriptList = File.Exists(scriptsJson)
                ? JsonSerializer.Deserialize(await File.ReadAllTextAsync(scriptsJson), ScriptListContext.Default.ListString) ?? []
                : [Path.Join(chapter, "Fix")];   // fallback

            WriteLine();
            WriteLine($"===== {LocalizedText.ApplyPatch1} {chapter.ToUpperInvariant()} =====");
            WriteLine($"{LocalizedText.ApplyPatch2} {dataWinPath}");

            if (_addBorders && File.Exists(Path.Combine(scriptsPath, chapter, PatcherFiles.BordersScriptName + ".csx")))
                scriptList.Insert(0, Path.Combine(chapter, PatcherFiles.BordersScriptName));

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

                SourceFileResolver srcResolver = new(searchPaths: ImmutableArray<string>.Empty,
                                                     baseDirectory: Path.GetDirectoryName(Path.GetFullPath(scriptPath))!);
                await CSharpScript.RunAsync(script, _scriptOptions.WithSourceResolver(srcResolver), globals: scriptGlobals);

                scriptGlobals.Data = null;
            }
            
            WriteLine(LocalizedText.ApplyPatch8);
            await using (var fileStream = FileUtil.CreateFile(outputFile ?? dataWinPath))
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
}
