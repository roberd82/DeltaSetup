using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DeltaSetup.Gui.Pages;

public partial class FinishPage : UserControl, IWizardPage {
	public bool UsesBanner => true;
	public string NextText => Strings.FinishButton;
	public bool BackEnabled => false;
	public bool CancelEnabled => false;

	public FinishPage()
	{
		InitializeComponent();
	}
}