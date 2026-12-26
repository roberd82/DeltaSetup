using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DeltaSetup.Core;

namespace DeltaSetup.Gui.Dialogs;

public partial class MessageDialog : Window {
	// What Esc means; closing the window gives the result type's default, which matches.
	private object _dismissResult = false;

	public MessageDialog() {
		InitializeComponent();
	}

	private MessageDialog(string message, bool question) : this() {
		Title = Strings.AppName;
		MessageText.Text = message;
		YesButton.Content = question ? Strings.Yes : Strings.Ok;
		NoButton.Content = Strings.No;
		NoButton.IsVisible = question;
		CancelButton.Content = Strings.CancelButton;
	}

	// Yes/No question; closing the window or pressing Esc counts as No.
	public static Task<bool> AskAsync(Window owner, string message) {
		var dialog = new MessageDialog(message, true) { Icon = owner.Icon };
		return dialog.ShowDialog<bool>(owner);
	}

	// Yes/No/Cancel; closing the window or pressing Esc counts as Cancel.
	public static Task<RestoreChoice> AskRestoreAsync(Window owner, string message) {
		var dialog = new MessageDialog(message, true) { Icon = owner.Icon, _dismissResult = RestoreChoice.Cancel };
		dialog.CancelButton.IsVisible = true;
		return dialog.ShowDialog<RestoreChoice>(owner);
	}

	// Information with a single OK button.
	public static Task ShowAsync(Window owner, string message) {
		var dialog = new MessageDialog(message, false) { Icon = owner.Icon };
		return dialog.ShowDialog<bool>(owner);
	}

	protected override void OnKeyDown(KeyEventArgs e) {
		base.OnKeyDown(e);

		if (e.Key == Key.Escape) {
			Close(_dismissResult);
		}
	}

	private bool IsRestoreQuestion => _dismissResult is RestoreChoice;

	private void OnYes(object? sender, RoutedEventArgs e) =>
		Close(IsRestoreQuestion ? RestoreChoice.Restore : (object)true);

	private void OnNo(object? sender, RoutedEventArgs e) =>
		Close(IsRestoreQuestion ? RestoreChoice.Keep : (object)false);

	private void OnCancel(object? sender, RoutedEventArgs e) => Close(_dismissResult);
}