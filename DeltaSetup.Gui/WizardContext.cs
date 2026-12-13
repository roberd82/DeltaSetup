using System;
using DeltaSetup.Core;

namespace DeltaSetup.Gui;

public sealed class WizardContext
{
	public WizardState State { get; } = new WizardState();

	// Raised by a page when something changed that affects Back/Next/Cancel.
	public event Action? ButtonsChanged;

	public void NotifyButtonsChanged()
	{
		ButtonsChanged?.Invoke();
	}
}