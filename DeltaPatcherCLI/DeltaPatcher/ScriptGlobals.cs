using UndertaleModLib;
using UndertaleModLib.Project;

namespace DeltaPatcherCLI;

public class ScriptGlobals
{
    public class ScriptException : UndertaleModLib.Scripting.ScriptException
    {
        public ScriptException() : base() { }
        public ScriptException(string msg) : base(msg) { }
    }

    public UndertaleData? Data { get; set; }
    public string? FilePath { get; set; }
    public string? ScriptPath { get; set; }
    public string? ExePath { get; set; }                     // set what path the script should treat as the "ExePath"

    public Action<Action> MainThreadAction => static (f) => f();

    public void EnsureDataLoaded()
    {
        if (Data is null) throw new ScriptException("No data file is currently loaded!");
    }
    
    public ProjectContext? Project => null;

    public bool ScriptQuestion(string message) => true;     // always answer yes to proceed with the script

    public string? PreChosenDirectory { get; set; }          // pre-set a directory in case the script asks for one
    public string? PromptChooseDirectory() => string.IsNullOrWhiteSpace(PreChosenDirectory) ? null : PreChosenDirectory;

    public void ScriptMessage(string message)
    {
        Program.WriteLine(message);
    }
    public void ScriptWarning(string message)
    {
        Program.WriteLine($"[{LocalizedText.Warning1}] {message}");
    }
    public void ScriptError(string message)
    {
        var text = $"[{LocalizedText.Error1}] {message}";
        Program.WriteLine(text, onlyToFile: true);

        Console.Error.WriteLine(text);
    }

    public void SetProgressBar(string message, string status, double currentValue, double maxValue) { }
    public void UpdateProgressValue(double currentValue) { }
    public void IncrementProgress() { }
    public int GetProgress() => -1;

    // A message box only makes sense when somebody is looking at this console. When the output is
    // redirected (the installer runs the patcher that way) nobody would see it, and the patch would
    // wait for a click forever, so the text goes to the log instead.
    public void ShowMessage(string message)
    {
        if (Program.UseNativeDialogs && OperatingSystem.IsWindows())
            Win32API.ShowMessage(message);
        else
            Program.WriteLine($"{LocalizedText.ScriptMessage1} {message}");
    }
    public void ShowWarning(string message)
    {
        if (Program.UseNativeDialogs && OperatingSystem.IsWindows())
            Win32API.ShowWarning(message);
        else
            Program.WriteLine($"{LocalizedText.ScriptWarning1} {message}");
    }
}
