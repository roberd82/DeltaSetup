using DeltaSetup.Shared;

namespace DeltaPatcherCLI;

internal partial class Program
{
    // What the command line says, apart from the settings kept in Program's own fields.
    private sealed class Arguments
    {
        public string GamePath = "";
        public string ScriptsPath = "";
        public string? OutputPath;
        public string? LogPath;
        public string? BordersPath;         // only when --borders names a folder
        public bool KeepTemp;
        public readonly List<string> OverridePaths = [];
    }

    // Null to carry on, otherwise the exit code to stop with. "options" is filled as far as parsing got,
    // so a failure half way still finds --log.
    private static int? ParseArguments(string[] args, Arguments options)
    {
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case PatcherOptions.Help:
                    WriteUsage();
                    return PatcherExitCodes.Success;
                case PatcherOptions.Game when i + 1 < args.Length:
                    options.GamePath = GameLayout.ResolveGameFolder(args[++i]);
                    break;
                case PatcherOptions.Scripts when i + 1 < args.Length:
                    options.ScriptsPath = args[++i];
                    break;
                case PatcherOptions.Output or "--out" or "-o" when i + 1 < args.Length:
                    options.OutputPath = args[++i];
                    break;
                case PatcherOptions.Log when i + 1 < args.Length:
                    options.LogPath = Path.GetFullPath(args[++i]);
                    break;
                case PatcherOptions.KeepTemp:
                    options.KeepTemp = true;
                    break;
                case PatcherOptions.MakeBackups:
                    _makeBackups = true;
                    break;
                case PatcherOptions.Override when i + 1 < args.Length:
                    options.OverridePaths.Add(args[++i]);
                    break;
                case PatcherOptions.Files when i + 1 < args.Length:
                    if (ParseParts(args[++i]) is not { } parts)
                    {
                        WriteLine(LocalizedText.InvalidParts);
                        return PatcherExitCodes.BadArguments;
                    }
                    _filesToPatch = parts;
                    break;
                case PatcherOptions.Borders:
                    _addBorders = true;
                    // copied later, once everything else has been checked
                    if (i + 1 < args.Length && Directory.Exists(args[i + 1]))
                        options.BordersPath = args[++i];
                    break;
                case var flag when GamePlatforms.Flags.TryGetValue(flag, out var platform):
                    _targetPlatform = platform;
                    break;
                default:
                    WriteLine("\"" + args[i] + "\"" + LocalizedText.UnknowArgument);
                    return PatcherExitCodes.BadArguments;
            }
        }

        return null;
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
            ? $"DeltaPatcherCLI.exe --game \"C:\\Games\\{GameLayout.GameName}\" --scripts \"C:\\Temp\\scripts\""
            : $"DeltaPatcherCLI --game \"/home/User/Games/{GameLayout.GameName}\" --scripts \"/home/User/Temp/scripts\"");
    }

    // "menu,ch1,chapter5" -> 0, 1, 5. Null when a name is unknown or there is none: patching only
    // some of what was asked for would look like success.
    private static List<int>? ParseParts(string list)
    {
        var parts = new List<int>();
        var valid = true;

        foreach (var entry in list.Split(','))
        {
            var name = entry.Trim();
            if (name.Length == 0)
                continue;

            if (!GameParts.TryParse(name, out var part))
            {
                WriteLine($"{LocalizedText.UnknownPart} {name}");
                valid = false;
                continue;
            }

            if (!parts.Contains(part))
                parts.Add(part);
        }

        return valid && parts.Count > 0 ? parts : null;
    }
}
