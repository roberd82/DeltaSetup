using System;
using DeltaSetup.Core;

namespace DeltaSetup.Gui;

public sealed class WizardContext
{
	public WizardState State { get; } = new();
	
	// Set by the main window: moves the wizard to the next page.
	public Action? GoNext { get; set; }
	public Action? GoBack { get; set; }

	// Raised by a page when something changed that affects Back/Next/Cancel.
	public event Action? ButtonsChanged;

	public void NotifyButtonsChanged()
	{
		ButtonsChanged?.Invoke();
	}
}
