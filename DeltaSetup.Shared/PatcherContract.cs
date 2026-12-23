namespace DeltaSetup.Shared;

// The command line options of the patcher: spelled out here once, so the installer and the patcher can't drift apart.
public static class PatcherOptions {
    public const string Game = "--game";
    public const string Scripts = "--scripts";
    public const string Output = "--output";
    public const string Override = "--override";
    public const string MakeBackups = "--make-backups";
    public const string Files = "--files";
    public const string Borders = "--borders";
    public const string Log = "--log";
    public const string KeepTemp = "--keep-temp";
    public const string Help = "--help";
}

public static class PatcherExitCodes {
    public const int Success = 0;
    public const int BadArguments = 1;   // unknown option, missing or wrong paths
    public const int Failure = 2;        // the patch itself failed
}

// Names of the files and folders the patcher creates.
public static class PatcherFiles {
    public const string BackupExtension = ".bak";     // the original file, kept with --make-backups
    public const string StagedExtension = ".tmp";     // the patched file, next to the original until commit
    public const string ReplacedExtension = ".old";   // the original file, only exist when swapping the patched file
    public const string LogFileName = "deltapatcher-log.txt";
    public const string ApktoolFileName = "apktool.jar";   // must be next to the patcher for Android
    public const string BordersFolderName = "borders";     // next to the scripts folder
    public const string BordersScriptName = "borders";     // the chapter's borders.csx
    public const string PacksFolderName = "packs";         // folder int the output directory where Android packs are written
}
