using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using DeltaSetup.Core;

namespace DeltaSetup.Gui.Pages;

public partial class OptionsPage : UserControl, IWizardPage
{
	// One entry of the component list.
	private sealed class ComponentRow
	{
		public required CheckBox Box { get; init; }
		public required StackPanel Panel { get; init; }
		public required string Description { get; init; }
		public Action<bool>? OnChanged { get; init; }
		public bool Locked { get; set; }
	}

	private readonly WizardContext _ctx;
	private readonly ComponentRow _bordersRow;

	public string Title => Strings.OptionsTitle;
	public string Subtitle => Strings.OptionsSubtitle;

	// Parameterless constructor only so the Rider previewer can instantiate the page.
	public OptionsPage() : this(new WizardContext())
	{
	}

	public OptionsPage(WizardContext ctx)
	{
		_ctx = ctx;
		InitializeComponent();

		IntroText.Text = Strings.ComponentsIntro;
		PlatformLabel.Text = Strings.PlatformLabel;
		ComponentsLabel.Text = Strings.ComponentsLabel;
		DescriptionLabel.Text = Strings.DescriptionLabel;

		// Tunnel = runs before the ListBox's own key handling, so it can't swallow Space/Enter.
		ComponentList.AddHandler(InputElement.KeyDownEvent, OnComponentKeyDown, RoutingStrategies.Tunnel);

		BuildPlatformCombo();

		// Deltranslate mod: always installed, so the row is locked and has no handler.
		AddComponent(Strings.ComponentMod, Strings.ComponentModDescription,
			true, true, null);

		// Language files: the state stores the opposite ("skip"), so invert it.
		AddComponent(Strings.ComponentLang, Strings.ComponentLangDescription,
			!_ctx.State.SkipLangFiles, false,
			isOn => _ctx.State.SkipLangFiles = !isOn);

		_bordersRow = AddComponent(Strings.ComponentBorders, Strings.ComponentBordersDescription,
			_ctx.State.UseBorders, false,
			isOn => _ctx.State.UseBorders = isOn);

		ComponentList.SelectedIndex = 0;
		UpdatePlatformControls();
	}

	public void OnShown()
	{
		// So Space/Enter work immediately, without clicking the list first.
		ComponentList.Focus();
	}

	private void BuildPlatformCombo()
	{
		foreach (PlatformInfo platform in Platforms.All)
		{
			PlatformCombo.Items.Add(Strings.PlatformName(platform.Id));
		}

		PlatformCombo.SelectedIndex = 0;
		PlatformCombo.SelectionChanged += OnPlatformChanged;

		// With a single platform there is nothing to choose, so give the space away.
		if (Platforms.All.Count <= 1)
		{
			PlatformPanel.IsVisible = false;
			RootGrid.ColumnDefinitions[0].Width = new GridLength(0);
			RootGrid.ColumnDefinitions[1].Width = new GridLength(0);
		}
	}

	private ComponentRow AddComponent(string name, string description,
		bool isChecked, bool locked, Action<bool>? onChanged)
	{
		// The checkbox has no text, so clicking the label can't toggle it.
		CheckBox box = new CheckBox
		{
			IsChecked = isChecked,
			Focusable = false,   // the list handles the keyboard, not the checkbox
			Padding = new Thickness(0),
			MinWidth = 0,
			MinHeight = 26,
			VerticalAlignment = VerticalAlignment.Center
		};
		AutomationProperties.SetName(box, name);   // screen readers get the name

		TextBlock label = new TextBlock
		{
			Text = name,
			VerticalAlignment = VerticalAlignment.Center
		};

		StackPanel panel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6
		};
		panel.Children.Add(box);
		panel.Children.Add(label);

		ComponentRow row = new ComponentRow
		{
			Box = box,
			Panel = panel,
			Description = description,
			OnChanged = onChanged
		};

		SetLocked(row, locked);

		ListBoxItem item = new ListBoxItem
		{
			Content = panel,
			Tag = row
		};

		// A click on the checkbox toggles it, selects its row and keeps keyboard focus on the list.
		box.Click += (sender, e) =>
		{
			row.OnChanged?.Invoke(box.IsChecked == true);
			ComponentList.SelectedItem = item;
			ComponentList.Focus();
		};

		ComponentList.Items.Add(item);
		return row;
	}

	// A locked row looks greyed out and its checkbox ignores clicks. Clicking anywhere
	// else on the row still selects it, so its description can be read.
	private static void SetLocked(ComponentRow row, bool locked)
	{
		row.Locked = locked;
		row.Box.IsHitTestVisible = !locked;
		row.Panel.Opacity = locked ? 0.5 : 1.0;
	}

	private void UpdatePlatformControls()
	{
		// Platforms that always need borders show the row ticked and locked.
		bool forced = _ctx.State.Platform.ForceBorders;
		_bordersRow.Box.IsChecked = forced || _ctx.State.UseBorders;
		SetLocked(_bordersRow, forced);
	}

	private void OnPlatformChanged(object? sender, SelectionChangedEventArgs e)
	{
		int index = PlatformCombo.SelectedIndex;

		if (index >= 0)
		{
			_ctx.State.Platform = Platforms.All[index];
			UpdatePlatformControls();
		}
	}

	private void OnComponentSelected(object? sender, SelectionChangedEventArgs e)
	{
		if (ComponentList.SelectedItem is ListBoxItem { Tag: ComponentRow row })
		{
			DescriptionText.Text = row.Description;
		}
	}

	private void OnComponentKeyDown(object? sender, KeyEventArgs e)
	{
		if (e.Key != Key.Space && e.Key != Key.Enter)
		{
			return;
		}

		if (ComponentList.SelectedItem is ListBoxItem { Tag: ComponentRow row })
		{
			e.Handled = true;

			if (!row.Locked)
			{
				row.Box.IsChecked = row.Box.IsChecked != true;
				row.OnChanged?.Invoke(row.Box.IsChecked == true);
			}
		}
	}
}