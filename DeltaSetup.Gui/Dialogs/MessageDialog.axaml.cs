using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DeltaSetup.Gui.Dialogs;

public partial class MessageDialog : Window {
	public MessageDialog() {
		InitializeComponent();
	}

	private MessageDialog(string message, bool question) : this() {
		Title = Strings.AppName;
		MessageText.Text = message;
		YesButton.Content = question ? Strings.Yes : Strings.Ok;
		NoButton.Content = Strings.No;
		NoButton.IsVisible = question;
	}

	// Yes/No question; closing the window or pressing Esc counts as No.
	public static Task<bool> AskAsync(Window owner, string message) {
		var dialog = new MessageDialog(message, true) { Icon = owner.Icon };
		return dialog.ShowDialog<bool>(owner);
	}

	// Information with a single OK button.
	public static Task ShowAsync(Window owner, string message) {
		var dialog = new MessageDialog(message, false) { Icon = owner.Icon };
		return dialog.ShowDialog<bool>(owner);
	}

	protected override void OnKeyDown(KeyEventArgs e) {
		base.OnKeyDown(e);

		if (e.Key == Key.Escape) {
			Close(false);
		}
	}

	private void OnYes(object? sender, RoutedEventArgs e) => Close(true);

	private void OnNo(object? sender, RoutedEventArgs e) => Close(false);
}