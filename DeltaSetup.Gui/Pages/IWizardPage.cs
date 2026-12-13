namespace DeltaSetup.Gui.Pages;

public interface IWizardPage
{
	string Title => "";
	string Subtitle => "";
	bool UsesBanner => false;
	string NextText => Strings.NextButton;
	bool ShowBack => true;
	bool BackEnabled => true;
	bool NextEnabled => true;
	bool CancelEnabled => true;

	void OnShown() { }
}