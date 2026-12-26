using Avalonia.Controls;

namespace DeltaSetup.Gui.Pages;

public partial class FinishPage : UserControl, IWizardPage {
	public bool UsesBanner => true;
	public string NextText => Strings.FinishButton;
	public bool BackEnabled => false;
	public bool CancelEnabled => false;
	public bool BlocksClosing => true;

	public FinishPage()
	{
		InitializeComponent();
		
		HeadingText.Text = Strings.FinishedHeading;
		BodyText.Text = Strings.FinishedText1 + "\n\n" + Strings.FinishedText2;
	}
}