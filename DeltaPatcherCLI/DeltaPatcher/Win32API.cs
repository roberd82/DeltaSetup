using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DeltaPatcherCLI;

[SupportedOSPlatform("windows")]
internal static class Win32API
{
	private const uint MB_OK = 0x00000000;
	private const uint MB_ICONWARNING = 0x00000030;
	private const uint MB_ICONINFORMATION = 0x00000040;
	
	private const uint MB_SETFOREGROUND = 0x00010000;
	private const uint MB_TOPMOST = 0x00040000;
	
	[DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

	public static void ShowMessage(string message) =>
		Show(message, LocalizedText.MessageCaption, MB_ICONINFORMATION);

	public static void ShowWarning(string message) =>
		Show(message, LocalizedText.WarningCaption, MB_ICONWARNING);

	private static void Show(string text, string caption, uint icon) =>
		MessageBox(IntPtr.Zero, text ?? "", caption, MB_OK | icon | MB_SETFOREGROUND | MB_TOPMOST);
}
