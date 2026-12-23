using System.Runtime.Versioning;
using Microsoft.Win32;
using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public static class GameLocator
{
    public const string SteamAppId = "1671210";

    // Full search: Steam first, then fixed locations. Only installs that are valid for the
    // selected platform count. Returns null if nothing is found.
    public static string? Find(PlatformInfo platform)
    {
        return FindInSteamRoots(GetSteamRoots(), platform) ?? FindInDriveFallbacks(platform);
    }

    public static string? FindInSteamRoots(IEnumerable<string> steamRoots, PlatformInfo platform)
    {
        var all = new List<string>();
        var withApp = new List<string>();

        foreach (var root in steamRoots)
        {
            var libraries = SteamLibraryReader.Read(root, SteamAppId);

            foreach (var library in libraries.All)
            {
                FsUtil.AddUnique(all, library);
            }

            foreach (var library in libraries.WithApp)
            {
                FsUtil.AddUnique(withApp, library);
            }
        }

        // Libraries that list the game are tried first, then every other library.
        foreach (var library in withApp.Concat(all))
        {
            var found = FindInLibrary(library, platform);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    public static string? FindInLibrary(string library, PlatformInfo platform)
    {
        var steamapps = Path.Combine(library, "steamapps");
        var manifest = Path.Combine(steamapps, "appmanifest_" + SteamAppId + ".acf");

        var appId = "";
        var installDir = "";

        foreach (var line in FsUtil.ReadLinesOrEmpty(manifest))
        {
            if (!VdfReader.TryParseLine(line, out var key, out var value))
            {
                continue;
            }

            if (key.Equals("appid", StringComparison.OrdinalIgnoreCase))
            {
                appId = value;
            }
            else if (key.Equals("installdir", StringComparison.OrdinalIgnoreCase))
            {
                installDir = value;
            }
        }

        if (appId == SteamAppId && installDir.Length > 0)
        {
            var candidate = Path.Combine(steamapps, "common", installDir);
            if (GameValidator.IsValidGameFolder(platform, candidate))
            {
                return candidate;
            }
        }

        var fallback = Path.Combine(steamapps, "common", GameLayout.GameName);
        return GameValidator.IsValidGameFolder(platform, fallback) ? fallback : null;
    }

    public static IEnumerable<string> GetSteamRoots()
    {
        if (OperatingSystem.IsWindows())
        {
            return GetWindowsSteamRoots();
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (OperatingSystem.IsMacOS())
        {
            return [Path.Combine(home, "Library", "Application Support", "Steam")];
        }

        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        var dataHome = string.IsNullOrEmpty(xdg) ? Path.Combine(home, ".local", "share") : xdg;

        return [
            Path.Combine(dataHome, "Steam"),
            Path.Combine(home, ".steam", "steam"),
            Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
            Path.Combine(home, "snap", "steam", "common", ".local", "share", "Steam")
        ];
    }

    [SupportedOSPlatform("windows")]
    private static List<string> GetWindowsSteamRoots()
    {
        var roots = new List<string>();

        string?[] fromRegistry = [
            ReadSteamRegistry(RegistryHive.CurrentUser, RegistryView.Default, "SteamPath"),
            ReadSteamRegistry(RegistryHive.LocalMachine, RegistryView.Registry32, "InstallPath"),
            ReadSteamRegistry(RegistryHive.LocalMachine, RegistryView.Registry64, "InstallPath")
        ];

        foreach (var path in fromRegistry)
        {
            if (!string.IsNullOrEmpty(path))
            {
                roots.Add(path);
            }
        }

        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
        return roots;
    }

    [SupportedOSPlatform("windows")]
    private static string? ReadSteamRegistry(RegistryHive hive, RegistryView view, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(@"Software\Valve\Steam");
            return key?.GetValue(valueName) as string;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException
            or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    // Non-Steam installs in the usual spots, on every ready drive (Windows only).
    private static string? FindInDriveFallbacks(PlatformInfo platform)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        string[] relative = [
            @"Program Files (x86)\Steam\steamapps\common\" + GameLayout.GameName,
            @"Program Files (x86)\" + GameLayout.GameName,
            GameLayout.GameName,
            @"Program Files\"  + GameLayout.GameName
        ];

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady)
            {
                continue;
            }

            foreach (var rel in relative)
            {
                var candidate = Path.Combine(drive.RootDirectory.FullName, rel);
                if (GameValidator.IsValidGameFolder(platform, candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }
}