using System;

namespace DeltaSetup.Gui;

// All user-visible text lives here, so translators edit one file.
public static class Strings
{
    // Options page (title and subtitle are new strings, not in setup.iss)
    public static string OptionsTitle => "Installation options";
    public static string OptionsSubtitle => "Choose what will be installed.";
    public static string ComponentsIntro => "Check the components you want to install and uncheck the components you don't want to install. Click Next to continue.";
    public static string PlatformLabel => "Select the target platform:";
    public static string BordersCheckbox => "Add console-exclusive borders";
    public static string ChaptersLabel => "Only install the selected patches:";
    public static string MenuName => "Menu";
    public static string ChapterName(int number) => "Chapter " + number;
    public static string SkipLangFiles => "Skip downloading language files";
    public static string MakeBackups => "Back up original files";
    public static string ComponentsLabel => "Select components to install:";
    public static string DescriptionLabel => "Description";

    public static string ComponentMod => "Deltranslate mod";
    public static string ComponentModDescription => "The translation itself. This component is always installed.";

    public static string ComponentLang => "Language files";
    public static string ComponentLangDescription => "The language files for the translation. Uncheck this to skip downloading them.";

    public static string ComponentBorders => "Borders";
    public static string ComponentBordersDescription => "Adds the console-exclusive borders to the game.";

    // Game path page
    public static string GamePathTitle => "Select the DELTARUNE folder";
    public static string GamePathSubtitle => "Where is the game installed?";
    public static string GamePathInstructions =>
        "Select the folder containing \"DELTARUNE.exe\" and the \"chapter1_windows\" ... \"chapter5_windows\" folders.";
    public static string TypicalPathPrefix => "Typically it looks like this: ";
    public static string GameFolderHeader => "DELTARUNE folder";
    public static string OutputFolderHeader => "Output folder";
    public static string Browse => "Browse...";
    public static string GameNotFound =>
        "DELTARUNE (Chapters 1-5) was not found in the default folders. Please specify the path manually.";
    public static string GameFolderInvalid =>
        "The required DELTARUNE game files were not found in the specified folder!";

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

    public static string TypicalGamePath
    {
        get
        {
            if (OperatingSystem.IsWindows())
            {
                return @"C:\Program Files (x86)\Steam\steamapps\common\DELTARUNE";
            }

            if (OperatingSystem.IsMacOS())
            {
                return "~/Library/Application Support/Steam/steamapps/common/DELTARUNE";
            }

            return "~/.local/share/Steam/steamapps/common/DELTARUNE";
        }
    }
}