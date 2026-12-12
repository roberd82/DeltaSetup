namespace DeltaSetup.Core;

public static class PatcherArgs
{
	public static List<string> Build(WizardState state, string scriptsDir, IReadOnlyList<string> overrideDirs)
	{
		List<string> args = [
			"--game", state.GamePath,
			"--scripts", scriptsDir
		];

		if (state.Platform.NeedsOutputPath)
		{
			args.Add("--output");
			args.Add(state.OutputPath);
		}

		if (state.Platform.CliFlag.Length > 0)
		{
			args.Add(state.Platform.CliFlag);
		}

		foreach (var dir in overrideDirs)
		{
			args.Add("--override");
			args.Add(dir);
		}

		if (state.MakeBackups)
		{
			args.Add("--make-backups");
		}

		var selected = new List<string>();
		for (var i = 0; i < state.ChapterSelected.Length; i++)
		{
			if (state.ChapterSelected[i])
			{
				selected.Add("ch" + i);
			}
		}

		if (selected.Count == 0)
		{
			throw new InvalidOperationException("At least one chapter must be selected.");
		}

		if (selected.Count < state.ChapterSelected.Length)
		{
			args.Add("--files");
			args.Add(string.Join(",", selected));
		}

		if (state.NeedsBorders)
		{
			args.Add("--borders");
		}

		return args;
	}
}