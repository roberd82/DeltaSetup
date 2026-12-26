using System.Threading.Tasks;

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
	
	// True while the page is doing work that must not be abandoned silently.
	bool IsBusy => false;

	// False once the work has reached a point of no return (the patcher is running).
	bool CanInterrupt => true;
	
	// True once the only way out is through the wizard's own buttons.
	bool BlocksClosing => false;
	
	// Text of an extra button to the left of Back; null hides it.
	string? ExtraButtonText => null;

	Task OnExtraButtonAsync() => Task.CompletedTask;

	// Cancels running work and completes when it has stopped.
	Task StopAsync() => Task.CompletedTask;

	void OnShown() { }
}
