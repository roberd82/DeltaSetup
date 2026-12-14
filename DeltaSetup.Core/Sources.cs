namespace DeltaSetup.Core;

public sealed record DownloadSource(string FileName, string Url, string MirrorUrl);

public static class Sources {
	public static readonly DownloadSource Lang = new(
		"lang.7z",
		"https://github.com/Lazy-Desman/EngDeltranslatePack/releases/download/latest/lang.7z",
		"https://github.com/Lazy-Desman/EngDeltranslatePack/releases/download/latest/lang.7z");

	public static readonly DownloadSource Scripts = new(
		"scripts.7z",
		"https://github.com/Lazy-Desman/DeltranslatePatch/releases/download/latest/scripts.7z",
		"https://github.com/Lazy-Desman/DeltranslatePatch/releases/download/latest/scripts.7z");

	public static readonly DownloadSource Borders = new(
		"borders.7z",
		"https://github.com/Lazy-Desman/DeltranslatePatch/releases/download/latest/borders.7z",
		"https://github.com/roberd82/DeltranslatePatch/releases/download/latest/borders.7z");

	// Platform override archives have no separate mirror.
	public static DownloadSource Override(int index, string url) =>
		new($"override_{index}.7z", url, url);
}
