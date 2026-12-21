namespace DeltaSetup.Shared;

public static class GameParts {
    public const int Menu = 0;
    public const int LastChapter = 9;   // Chapter folders: chapter<single digit>

    public static bool IsValid(int part) => part is >= Menu and <= LastChapter;

    // How --files names a part: ch0 (menu), ch1, ch2, ...
    public static string CliName(int part) {
        if (!IsValid(part)) {
            throw new ArgumentOutOfRangeException(nameof(part), part, "A part is the menu (0) or a chapter (1 to 9).");
        }

        return "ch" + part;
    }

    public static string CliList(IEnumerable<int> parts) => string.Join(",", parts.Select(CliName));

    // menu, chapter_select, selector, ch0, chapter0 (the menu) and ch1 ... ch9, chapter1 ... chapter9.
    public static bool TryParse(string? name, out int part) {
        part = Menu;
        var text = name?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(text)) {
            return false;
        }

        if (text is "menu" or "chapter_select" or "selector") {
            return true;
        }

        var number = text.StartsWith("chapter", StringComparison.Ordinal) ? text["chapter".Length..]
                   : text.StartsWith("ch", StringComparison.Ordinal) ? text["ch".Length..]
                   : "";

        if (number.Length != 1 || !char.IsAsciiDigit(number[0])) {
            return false;
        }

        part = number[0] - '0';
        return true;
    }

    // The folder of this part in the scripts: Menu, Chapter1, Chapter2, ... (also how the patcher's log names it).
    public static string ScriptsFolder(int part) => part == Menu ? "Menu" : "Chapter" + part;

    // The folder holding this part's data file, relative to the game folder: "" for the menu, chapter1_windows, ...
    public static string FolderName(int part, GamePlatform platform) =>
        part == Menu ? "" : "chapter" + part + platform.Suffix;
}
