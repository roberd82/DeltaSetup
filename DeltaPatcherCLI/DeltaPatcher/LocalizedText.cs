namespace DeltaPatcherCLI {
    internal static class LocalizedText {
        public const string CriticalError1 	    = "CRITICAL ERROR:";
        public const string ErrorLog1 	        = "Error details and installer log are saved to the file:";
        public const string ErrorLog2 	        = "Failed to write installer log to file";
        public const string ErrorLog3 	        = "(press any key to terminate the program)";
        public const string InnerException1 	= "Inner exception:";
        public const string PatchSuccess1 	    = "The patch has been applied successfully!";
        public const string PatchSuccess2 	    = "Now you can launch the translated game";
        public const string PathError1 	        = "The patch could not be applied due to path errors.";
        public const string ReadonlyWarningFile = "Warning - unable to check for (or remove) the \"Read-only\" attribute on the file";
        public const string ReadonlyWarningDir  = "Warning - unable to check for (or remove) the \"Read-only\" attribute on the directory or its file(s)";
        public const string ScriptError1 	    = "Script error:";
        public const string Usage1 	            = "Usage (--files is optional, if present only the specified files are patched):";
        public const string Usage2 	            = "DeltarunePatcherCLI.exe --game \"path_to_the_game\" --scripts \"path_to_scripts\" --files menu,ch1,chapter5";
        public const string Usage3 	            = "Example:";
        public const string ValidatePath1 	    = "Checking paths...";
        public const string Version1 	        = "Version {0}";
        public const string DevelopedBy1 	    = "Developed by LazyDesman";
        public const string Welcome1 	        = "DELTARUNE Translation Patcher CLI";
        public const string ValidatePath2 	    = "- Game folder:";
        public const string ValidatePath3 	    = "- Scripts folder:";
        public const string ValidatePath4 	    = "ERROR: Game folder not found";
        public const string ValidatePath5 	    = "ERROR: Script folder not found";
        public const string ValidatePath6 	    = "ERROR: DELTARUNE.exe not found";
        public const string ValidatePath7 	    = "All paths are correct";
        public const string ValidatePath8 	    = "Error checking paths:";
        public const string ApplyPatch1 	    = "PATCHING:";
        public const string ApplyPatch2 	    = "- Game file:";
        public const string ApplyPatch3 	    = "Patch script:";
        public const string ApplyPatch4 	    = "Game file not found:";
        public const string ApplyPatch5 	    = "Patch script not found:";
        public const string ApplyPatch6 	    = "- Reading data.win...";
        public const string ApplyPatch7 	    = "- Using the script...";
        public const string ApplyPatch8 	    = "- Saving changes...";
        public const string ApplyPatch9 	    = "successfully patched!";
        public const string ApplyPatchError1 	= "!!! ERROR WHILE PATCHING";
        public const string Error1 	            = "ERROR";
        public const string Warning1 	        = "WARNING";
        public const string ScriptMessage1      = "[SCRIPT MESSAGE]";
        public const string ScriptWarning1      = "[SCRIPT WARNING]";
        public const string CopyingFiles1       = "Copying game files...";
        public const string PackagingPacks1     = "Making packs:";
        public const string Done1               = "Done!";
        public const string BordersError1       = "The borders directory was not found!";
        public const string UnknowArgument      = " is an unknow argument! Exiting pathcer...";
    }
}
