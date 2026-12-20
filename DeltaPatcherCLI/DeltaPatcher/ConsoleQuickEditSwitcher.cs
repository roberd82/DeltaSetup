using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DeltaPatcherCLI;

// https://stackoverflow.com/a/36720802/12136394
public static class ConsoleQuickEditSwitcher
{
    private const uint ENABLE_QUICK_EDIT = 0x0040;
    private const uint ENABLE_EXTENDED_FLAGS = 0x0080;
    private const int STD_INPUT_HANDLE = -10;
    
    private static bool? _wasEnabled;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);
    
    public static bool SwitchQuickMode(bool enable) => !OperatingSystem.IsWindows() || SwitchQuickModeWindows(enable);

    [SupportedOSPlatform("windows")]
    private static bool SwitchQuickModeWindows(bool enable)
    {
        var handle = GetStdHandle(STD_INPUT_HANDLE);

        if (!GetConsoleMode(handle, out var mode))
            return false;

        _wasEnabled ??= (mode & ENABLE_QUICK_EDIT) != 0;

        var quickEdit = enable && _wasEnabled.Value;
        var newMode = (quickEdit ? mode | ENABLE_QUICK_EDIT : mode & ~ENABLE_QUICK_EDIT) | ENABLE_EXTENDED_FLAGS;

        return newMode == mode || SetConsoleMode(handle, newMode);
    }
}
