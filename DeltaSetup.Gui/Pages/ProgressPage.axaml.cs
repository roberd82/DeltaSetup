using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DeltaSetup.Gui.Pages;

public partial class ProgressPage : UserControl, IWizardPage {
	public string Title => "Installing";	// Installation Complete
	public string Subtitle => "Please wait while SURVEY_PROGRAM is being installed.";	// Setup was completed successfully.

	public ProgressPage() {
		InitializeComponent();
	}
}