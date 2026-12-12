using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DeltaSetup.Gui.Pages;

public partial class GamePathPage : UserControl, IWizardPage {
	public string Title => "Choose Install Location";
	public string Subtitle => "Choose the folder in which to install SURVEY_PROGRAM.";
	public string NextText => "Install";

	public GamePathPage()
	{
		InitializeComponent();
	}
}