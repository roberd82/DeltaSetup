using System;
using System.Collections.Generic;
using System.Linq;
using DeltaSetup.Core;
using DeltaSetup.Shared;

namespace DeltaSetup.Gui;

// All user-visible text lives here, so translators edit one file.
public static class Strings
{
    #region global text
    public const string AppName = "SURVEY_PROGRAM";
    public const string BackButton = "< Back";
    public const string NextButton = "Next >";
    public const string CancelButton = "Cancel";
    public const string InstallButton = "Install";
    public const string FinishButton = "Finish";
    public const string Yes = "Yes";
    public const string No = "No";
    public const string Ok = "OK";
    public const string ExitQuestion =
        "The installation is not complete. If you exit, the patch will not be installed.\n\n" +
        "You can complete the installation by running the setup program later.\n\n" +
        "Do you want to exit the setup program?";
    public const string WaitForPatch = "The patch is being applied. Please wait until it is finished.";
    #endregion
    
    #region WelcomePage
    public const string WelcomeTitle = "License Agreement";
    public const string WelcomeSubtitle = $"Please review the license terms before installing\n{AppName}.";
    public const string WelcomePageDown = "Press Page Down to see the rest of the agreement.";
    public const string WelcomeBottomText = $"If you accept the terms of the agreement, click I Agree to continue. You must accept the agreement to install {AppName}.";
    public const string WelcomeStartButton = "I Agree";
    public const string WelcomeTxtMissing = "The welcome text could not be loaded (Assets/welcome.txt).";
    #endregion
    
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
    public const string ComponentLangDescription = "Your translation. This is what gets loaded by the translation mod. Only uncheck this if you know what you're doing.";
    public const string ComponentBorders = "Borders";
    public const string ComponentBordersDescription = "Adds the console-exclusive borders to the game. Only optional on PC.";
    
    public const string AdvancedButton = "Advanced";
    public const string AdvancedTitle = "Advanced Options";
    public const string AdvancedIntro = "Only install the selected patches:";
    public const string AdvancedBackups = "Back up original files";
    public static string ChapterName(int number) => "Chapter " + number;
    public const string MenuName = "Menu";
    
    // Help dialog about offline installation
    public const string OfflineHelpLabel = "Offline help";
    public const string OfflineHelpTitle = "Offline Installation";
    public const string OfflineHelpIntro =
        "You can download the files without unpacking them and put them in the folder below. " +
        "The installer will ask whether to use each one, and downloads whatever is missing.";
    public const string OfflineHelpLang = "the language files";
    public const string OfflineHelpScripts = "the translation mod (always needed)";
    public const string OfflineHelpBorders = "needed only if you install borders";
    public static string OfflineHelpOverride(string platform, string fileName) =>
        $"extra files for {platform} only. Rename the download to {fileName}.";
    public const string OfflineHelpApktool =
        "required for Android, never downloaded by the installer. " +
        "Remove the version number from its name.";
    public const string OfflineHelpApktoolUrl = "https://github.com/iBotPeaches/Apktool/releases/latest";
    public const string CopyLinkAddress = "Copy link address";
    public const string CopyText = "Copy text";
    
    public const string JavaMissing = "Java was not found in PATH, but installing for Android needs it. Install Java and restart the installer.";
    public const string ApktoolNotFound = "apktool.jar was not found next to the installer. See Offline help below.";
    
    public static string PlatformName(GamePlatform platform)
    {
        return platform switch
        {
            GamePlatform.Windows => "Windows",
            GamePlatform.Droid => "Android (DeltaQuick)",
            GamePlatform.Mac => "macOS",
            GamePlatform.Linux => "Linux",
            _ => platform.ToString()
        };
    }
    #endregion
    
    #region GamePathPage
    public const string GamePathTitle = "Choose Location";
    public const string GamePathSubtitle = "Choose the folder in which the game is installed.";
    public const string TypicalPathPrefix = "Usually it looks like this: ";
    public const string RecommendedFreeSpace = "The recommended free space for the installation is 3GB.";
    public const string GameFolderHeader = "Game Folder";
    public const string OutputDefaultDescription = "If the Destination Folder is left empty, the Game Folder will be used.";
    public const string OutputFolderHeader = "Destination Folder";
    public const string Browse = "Browse...";
    public const string GameNotFound = "The game was not found in the default folders. Please specify the path manually.";
    public const string GameFolderInvalid = "The game's required files were not found in the specified folder!";
    public const string PathNotAbsolute = "Please enter a full path, not a relative one.";

    public static string GamePathInstructions(GamePlatform platform) {
        if (platform == GamePlatform.Mac) {
            return $"Select the folder containing {GameLayout.GameName.ToUpperInvariant()}.app.";
        }
        
        var suffix = platform.Suffix.TrimStart('_');
        return $"Select the folder containing the \"chapter1_{suffix}\", \"chapter2_{suffix}\", ... folders.";
    }

    public static string TypicalGamePath =>
        OperatingSystem.IsWindows()
            ? @"C:\Program Files (x86)\Steam\steamapps\common\" + GameLayout.GameName
            : OperatingSystem.IsMacOS()
                ? "~/Library/Application Support/Steam/steamapps/common/" + GameLayout.GameName
                : OperatingSystem.IsLinux()
                    ? "~/.local/share/Steam/steamapps/common/" + GameLayout.GameName
                    : throw new PlatformNotSupportedException();
    #endregion
    
    #region backups
    public const string RestoringBackups = "Restoring the original files...";
    public const string RestoreFailed = "Failed to restore the backed-up files: ";

    public static string RestoreBackupsQuestion(IReadOnlyList<string> files, bool replacedIfDeclined) {
        var list = string.Join("\n", files.Select(file => "    " + file));

        var ifNo = replacedIfDeclined
            ? "Choose No to keep the current files. The existing backups will then be REPLACED by backups of the current files."
            : "Choose No to keep the current files as they are. The existing backups will not be touched.";

        return "Backups from a previous installation were found:\n\n" + list +
               "\n\nRestore these original files before installing?\n" + ifNo +
               "\nChoose Cancel to go back without changing anything.";
    }
    #endregion
    
    #region ProgressPage
    public const string ProgressTitle = "Performing the installation";
    public const string ProgressSubtitle = "Please wait...";
    public const string ProgressCompleted = "Completed";
    public const string InstallCompleteTitle = "Installation Complete";
    public const string InstallCompleteSubtitle = "Setup was completed successfully.";
    public const string InstallFailedTitle = "Installation failed";
    public const string InstallFailedSubtitle = "The installation could not be completed.";

    public const string DownloadingLang = "Downloading language files...";
    public const string DownloadingScripts = "Downloading scripts...";
    public const string DownloadingBorders = "Downloading borders...";
    public const string DownloadingOverride = "Downloading override";
    public const string ExtractingPatcher = "Unpacking the patcher...";
    public const string ExtractingLang = "Unpacking language files...";
    public const string ExtractingScripts = "Unpacking scripts...";
    public const string ExtractingBorders = "Unpacking borders...";
    public const string ExtractingOverride = "Unpacking override";
    public const string Patching = "Applying the patch...";

    public static string ProgressText(InstallProgress p) {
        return (p.Step, p.Item) switch {
            (InstallStep.Downloading, InstallItem.Lang) => DownloadingLang,
            (InstallStep.Downloading, InstallItem.Scripts) => DownloadingScripts,
            (InstallStep.Downloading, InstallItem.Borders) => DownloadingBorders,
            (InstallStep.Downloading, InstallItem.Override) => $"{DownloadingOverride} {p.Index}/{p.Count}",
            (InstallStep.Extracting, InstallItem.Patcher) => ExtractingPatcher,
            (InstallStep.Extracting, InstallItem.Lang) => ExtractingLang,
            (InstallStep.Extracting, InstallItem.Scripts) => ExtractingScripts,
            (InstallStep.Extracting, InstallItem.Borders) => ExtractingBorders,
            (InstallStep.Extracting, InstallItem.Override) => $"{ExtractingOverride} {p.Index}",
            (InstallStep.Restoring, _) => RestoringBackups,
            (InstallStep.Patching, _) => Patching,
            _ => ""
        };
    }

    // Questions about files next to the installer
    public static string OfflineQuestion(OfflineKind kind, string fileName) {
        return kind == OfflineKind.Overrides
            ? "Override file(s) found next to installer. Use them instead of downloading?"
            : $"{fileName} file found next to installer. Use it instead of downloading it?";
    }
    #endregion

    #region error messages
    public const string DownloadFailed = "An error occurred while downloading files: ";
    public const string InstallError = "An error occurred during installation: ";
    public const string FilesLocked =
        "Unable to unpack the files - they cannot be accessed, possibly because they are being used by another process.";
    public const string ReadOnlyHint =
        "If the game folder has the \"Read-only\" attribute, then remove it (don't forget to \"Apply\") and try again.";
    public const string SearchingForGame = "Looking for the game...";
    public const string Translocated =
        "macOS is running the installer from a temporary location, so files next to it can't be seen. " +
        "Move the app to another folder with Finder and open it again.";
    public static string InstallerLogSaved(string path) => $"Details were saved to \"{path}\".";
    public static string UnexpectedError(string message, string? logPath) =>
        "Something went wrong: " + message + (logPath == null ? "" : "\n\n" + InstallerLogSaved(logPath));
    public const string PatcherStartFailed = "Failed to start patcher.";
    public const string PatchFailed = "Error applying patch: ";
    public const string PatchFailedLog = "The patcher log is saved to the file";
    public const string PatchFailedCode = "Error applying patch, error code: ";
    public static string DownloadFailedFile(string fileName) =>
        $"Failed to download {fileName} from both the main URL and the mirror.";
    public const string DownloadEndedEarly = "The download ended early.";
    public static string ExtractFailedFile(string fileName) => $"Failed to unpack {fileName}.";
    public const string NoPartsSelected = "At least one chapter must be selected.";
    public const string PatcherNotIncluded = "This build of the installer does not contain the patcher.";
    public const string OpenLogButton = "Open log";
    public static string OpenLogFailed(string path) => $"The log could not be opened. It is here: \"{path}\"";
    public const string ApktoolMissing =
        "Installing for Android requires the file apktool.jar, which is not included with the installer.\n\n" +
        "Download the latest apktool .jar from https://github.com/iBotPeaches/Apktool/releases, rename it to " +
        "apktool.jar (remove the version number), put it in the same folder as the installer and try again.\n\n" +
        "Expected folder:";

    public static string DescribeFailure(InstallResult result) {
        return result.Failure switch {
            InstallFailure.Download => DownloadFailed + "\n" + DownloadFailedFile(result.FileName ?? "") + "\n" +
                                       (result.DownloadIncomplete ? DownloadEndedEarly : result.Detail),
            InstallFailure.Extract => InstallError + "\n" + ExtractFailedFile(result.FileName ?? "") + "\n" + result.Detail,
            InstallFailure.Files => FilesLocked + "\n" + ReadOnlyHint + "\n\n" +
                                    (result.FileName == null ? "" : ExtractFailedFile(result.FileName) + "\n") + result.Detail,
            InstallFailure.NoPartsSelected => NoPartsSelected,
            InstallFailure.PatcherMissing or InstallFailure.PatcherStart => PatcherStartFailed + "\n" + result.Detail,
            InstallFailure.ApktoolMissing => ApktoolMissing + "\n" + result.Detail,
            InstallFailure.Restore => RestoreFailed + result.Detail,
            InstallFailure.JavaMissing => JavaMissing,
            InstallFailure.PatcherExit => result.Detail != null
                ? $"{PatchFailed}{result.Detail}\n\n{PatchFailedLog} \"{result.LogPath}\"."
                : $"{PatchFailedCode}{result.ExitCode}.",
            _ => InstallError + result.Detail
        };
    }
    #endregion

    #region FinishPage
    public const string FinishedHeading = $"Completing the\n{AppName} Setup Wizard";
    public const string FinishedText1 = $"{AppName} has been installed on your computer.";
    public const string FinishedText2 = "Click Finish to close the wizard.";
    #endregion
}
