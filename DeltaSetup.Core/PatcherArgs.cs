using DeltaSetup.Shared;

namespace DeltaSetup.Core;

public static class PatcherArgs
{
	public static List<string> Build(WizardState state, string scriptsDir, IReadOnlyList<string> overrideDirs,
									 string? logPath = null)
	{
		List<string> args = [
			PatcherOptions.Game, state.GamePath,
			PatcherOptions.Scripts, scriptsDir
		];

		// empty string means the output path is the same as the game path
		if (state.Platform.NeedsOutputPath && state.OutputPath != "")
		{
			args.Add(PatcherOptions.Output);
			args.Add(state.OutputPath);
		}

		if (logPath != null)
		{
			args.Add(PatcherOptions.Log);
			args.Add(logPath);
		}

		if (state.Platform.Kind.CliFlag.Length > 0)
		{
			args.Add(state.Platform.Kind.CliFlag);
		}

		foreach (var dir in overrideDirs)
		{
			args.Add(PatcherOptions.Override);
			args.Add(dir);
		}

		if (state.MakeBackups)
		{
			args.Add(PatcherOptions.MakeBackups);
		}

		// Nothing deselected means no --files at all: the patcher takes every part it finds.
		if (state.DeselectedParts.Count > 0) {
			var selected = state.SelectedParts;

			if (selected.Count == 0) {
				throw new InvalidOperationException("At least one chapter must be selected.");
			}

			args.Add(PatcherOptions.Files);
			args.Add(GameParts.CliList(selected));
		}

		if (state.NeedsBorders)
		{
			args.Add(PatcherOptions.Borders);
		}

		return args;
	}
}