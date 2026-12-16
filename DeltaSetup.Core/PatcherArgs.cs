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

		// Nothing deselected means no --files at all: the patcher takes every part it finds.
		if (state.DeselectedParts.Count > 0) {
			var selected = state.SelectedParts;

			if (selected.Count == 0) {
				throw new InvalidOperationException("At least one chapter must be selected.");
			}

			args.Add("--files");
			args.Add(string.Join(",", selected.Select(part => "ch" + part)));
		}

		if (state.NeedsBorders)
		{
			args.Add("--borders");
		}

		return args;
	}
}