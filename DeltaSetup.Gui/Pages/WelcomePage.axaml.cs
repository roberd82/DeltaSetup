using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DeltaSetup.Gui.Pages;

public partial class WelcomePage : UserControl, IWizardPage {
	public string Title => "License Agreement";
	public string Subtitle => "Please review the license terms before installing SURVEY_PROGRAM.";
	public string NextText => "I Agree";
	public bool ShowBack => false;

	public WelcomePage() {
		InitializeComponent();
	}
}