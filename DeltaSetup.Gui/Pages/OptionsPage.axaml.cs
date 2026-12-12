using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DeltaSetup.Gui.Pages;

public partial class OptionsPage : UserControl, IWizardPage {
	public string Title => "Choose components";
	public string Subtitle => "Choose which features of SURVEY_PROGRAM you want to install.";
	
	public OptionsPage() {
		InitializeComponent();
	}
}