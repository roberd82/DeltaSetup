using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DeltaSetup.Core;

namespace DeltaSetup.Gui.Dialogs;

public partial class AdvancedDialog : Window {
	private readonly WizardState? _state;
	private readonly List<(int Index, CheckBox Box)> _chapterBoxes = [];

	// Parameterless constructor only so the previewer can instantiate the window.
	public AdvancedDialog() {
		InitializeComponent();
	}

	private AdvancedDialog(WizardState state) : this() {
		_state = state;
		Title = Strings.AdvancedTitle;
		IntroText.Text = Strings.AdvancedIntro;
		BackupsBox.Content = Strings.AdvancedBackups;
		BackupsBox.IsChecked = state.MakeBackups;
		OkButton.Content = Strings.Ok;
		CancelButton.Content = Strings.CancelButton;

		for (var i = 0; i < state.ChapterSelected.Length; i++) {
			if (!state.ChapterPresent[i]) {
				continue;   // not in this game folder, so there is nothing to patch
			}

			var box = new CheckBox {
				Content = i == 0 ? Strings.MenuName : Strings.ChapterName(i),
				IsChecked = state.ChapterSelected[i]
			};
			box.IsCheckedChanged += (_, _) => UpdateOk();
			_chapterBoxes.Add((i, box));
			ChapterPanel.Children.Add(box);
		}

		UpdateOk();
	}

	// Changes apply only when OK is pressed; Cancel, Esc and the close button discard them.
	public static async Task ShowAsync(Window owner, WizardState state) {
		var dialog = new AdvancedDialog(state) { Icon = owner.Icon };

		if (await dialog.ShowDialog<bool>(owner)) {
			dialog.Apply();
		}
	}

	// The patcher refuses to run with nothing to patch, so OK needs at least one file ticked.
	private void UpdateOk() {
		OkButton.IsEnabled = _chapterBoxes.Any(entry => entry.Box.IsChecked == true);
	}

	private void Apply() {
		_state!.MakeBackups = BackupsBox.IsChecked == true;

		foreach (var (index, box) in _chapterBoxes) {
			_state.ChapterSelected[index] = box.IsChecked == true;
		}
	}

	protected override void OnKeyDown(KeyEventArgs e) {
		base.OnKeyDown(e);

		if (e.Key == Key.Escape) {
			Close(false);
		}
	}

	private void OnOk(object? sender, RoutedEventArgs e) => Close(true);

	private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
