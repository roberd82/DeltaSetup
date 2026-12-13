using System;

namespace DeltaSetup.Gui;

// All user-visible text lives here, so translators edit one file.
public static class Strings
{
    public const string AppName = "SURVEY_PROGRAM";
    public const string BackButton = "< Back";
    public const string NextButton = "Next >";
    public const string CancelButton = "Cancel";
    public const string InstallButton = "Install";
    public const string FinishButton = "Finish";
    
    #region OptionsPage
    public const string OptionsTitle = "Choose components";
    public const string OptionsSubtitle = $"Choose which features of {AppName} you want to install.";
    public const string ComponentsIntro = "Check the components you want to install and uncheck the components you don't want to install. Click Next to continue.";
    public const string PlatformLabel = "Select the target platform:";
    public const string ComponentsLabel = "Selected components";
    public const string DescriptionLabel = "Description";
    
    public const string ComponentMod = "Deltranslate mod";
    public const string ComponentModDescription = "The translation mod. It loads the downloaded translation. (Required)";
    public const string ComponentLang = "Language files";
    public const string ComponentLangDescription = "Your translation. These are what get loaded by the translation mod. Only uncheck this if you know what you're doing.";
    public const string ComponentBorders = "Borders";
    public const string ComponentBordersDescription = "Adds the console-exclusive borders to the game. Only optional on PC.";
    
    public static string ChapterName(int number) => "Chapter " + number;
    public const string MenuName = "Menu";
    #endregion
    
    #region GamePathPage
    public const string GamePathTitle = "Choose Location";
    public const string GamePathSubtitle = "Choose the folder in which the game is installed.";
    public const string TypicalPathPrefix = "Usually it looks like this: ";
    public const string GameFolderHeader = "Game Folder";
    public const string OutputFolderHeader = "Destination Folder";
    public const string Browse = "Browse...";
    public const string GameNotFound = "Chapters 1-5 was not found in the default folders. Please specify the path manually.";
    public const string GameFolderInvalid = "The games's required files were not found in the specified folder!";
    #endregion
    
    public static string PlatformName(string id)
    {
        return id switch
        {
            "PlatformWindows" => "Windows",
            "PlatformAndroid" => "Android (DeltaQuick)",
            "PlatformMac" => "MacOS",
            _ => id
        };
    }

    public static string GamePathInstructions(string id) {
        if (id == "PlatformMac") {
            return "Select the folder containing DELTARUNE.app.";
        }
        var platform = id switch {
            "PlatformWindows" => "windows",
            "PlatformAndroid" => "windows",
            "PlatformMac" => "mac",
            _ => id
        };
        return $"Select the folder containing the \"chapter1_{platform}\" ... \"chapter5_{platform}\" folders.";
    }

    public static string TypicalGamePath =>
        OperatingSystem.IsWindows()
            ? @"C:\Program Files (x86)\Steam\steamapps\common\DELTARUNE"
            : OperatingSystem.IsMacOS()
                ? "~/Library/Application Support/Steam/steamapps/common/DELTARUNE"
                : OperatingSystem.IsLinux()
                    ? "~/.local/share/Steam/steamapps/common/DELTARUNE"
                    : throw new PlatformNotSupportedException();
}
