using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using DeltaSetup.Core;
using DeltaSetup.Gui.Dialogs;
using DeltaSetup.Shared;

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
	
	private bool? _javaAvailable;   // null = not needed, or still being checked
	private int _javaCheckId;
	private bool _apktoolFound;
	private Window? _window;   // the one whose activation is being watched

	// Android needs Java and apktool.jar, so without both there is nothing to continue to.
	public bool NextEnabled => !_ctx.State.Platform.NeedsApktool || (_javaAvailable == true && _apktoolFound);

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
		JavaMessage.Text = Strings.JavaMissing;
		HelpLabel.Text = Strings.OfflineHelpLabel;
		ComponentsGroup.Header = Strings.ComponentsLabel;
		DescriptionGroup.Header = Strings.DescriptionLabel;

		// Tunnel = runs before the ListBox's own key handling, so it can't swallow Space/Enter.
		ComponentList.AddHandler(KeyDownEvent, OnComponentKeyDown, RoutingStrategies.Tunnel);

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
		CheckApktool();
		_ = Errors.RunAsync(RefreshJavaAsync);
	}

	private async void OnHelp(object? sender, RoutedEventArgs e)
	{
		if (TopLevel.GetTopLevel(this) is Window owner)
		{
			await Errors.RunAsync(() => OfflineHelpDialog.ShowAsync(owner));
		}
	}

	private void BuildPlatformCombo()
	{
		foreach (var platform in Platforms.EnabledPlatforms)
		{
			PlatformCombo.Items.Add(Strings.PlatformName(platform.Kind));
		}
		
		var current = Platforms.EnabledPlatforms.ToList().IndexOf(_ctx.State.Platform);

		if (current < 0)
		{
			current = 0;
			_ctx.State.Platform = Platforms.EnabledPlatforms[current];
		}

		PlatformCombo.SelectedIndex = current;
		PlatformCombo.SelectionChanged += OnPlatformChanged;

		// With a single platform there is nothing to choose. The column stays for the help button.
		if (Platforms.EnabledPlatforms.Count <= 1)
		{
			PlatformLabel.IsVisible = false;
			PlatformCombo.IsVisible = false;
		}
	}

	private ComponentRow AddComponent(string name, string description,
		bool isChecked, bool locked, Action<bool>? onChanged)
	{
		// The checkbox has no text, so clicking the label can't toggle it.
		var box = new CheckBox
		{
			IsChecked = isChecked,
			Focusable = false,   // the list handles the keyboard, not the checkbox
			Padding = new Thickness(0),
			MinWidth = 0,
			MinHeight = 0,
			VerticalAlignment = VerticalAlignment.Center
		};
		AutomationProperties.SetName(box, name);   // screen readers get the name

		var label = new TextBlock
		{
			Text = name,
			VerticalAlignment = VerticalAlignment.Center
		};

		var panel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6
		};
		panel.Children.Add(box);
		panel.Children.Add(label);

		var row = new ComponentRow
		{
			Box = box,
			Panel = panel,
			Description = description,
			OnChanged = onChanged
		};

		SetLocked(row, locked);

		var item = new ListBoxItem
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
		var forced = _ctx.State.Platform.Kind.AddBorders;
		_bordersRow.Box.IsChecked = forced ?? _ctx.State.UseBorders;
		SetLocked(_bordersRow, forced.HasValue);
	}

	private void OnPlatformChanged(object? sender, SelectionChangedEventArgs e)
	{
		int index = PlatformCombo.SelectedIndex;

		if (index >= 0)
		{
			_ctx.State.Platform = Platforms.EnabledPlatforms[index];
			UpdatePlatformControls();
			CheckApktool();
			_ = Errors.RunAsync(RefreshJavaAsync);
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
	
	// Coming back to the window after putting the file in place is enough to notice it.
	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnAttachedToVisualTree(e);

		_window = TopLevel.GetTopLevel(this) as Window;

		if (_window != null)
		{
			_window.Activated += OnWindowActivated;
		}
	}

	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		if (_window != null)
		{
			_window.Activated -= OnWindowActivated;
			_window = null;
		}

		base.OnDetachedFromVisualTree(e);
	}

	private void OnWindowActivated(object? sender, EventArgs e)
	{
		CheckApktool();
	}

	private void CheckApktool()
	{
		var path = Path.Combine(InstallEnvironment.FindOfflineFolder(), PatcherFiles.ApktoolFileName);

		_apktoolFound = !_ctx.State.Platform.NeedsApktool || File.Exists(path);
		ApktoolMessage.Text = InstallEnvironment.IsTranslocated ? Strings.Translocated : Strings.ApktoolNotFound;
		ApktoolMessage.IsVisible = !_apktoolFound;
		_ctx.NotifyButtonsChanged();
	}

	private async Task RefreshJavaAsync() {
		var id = ++_javaCheckId;
		_javaAvailable = null;
		JavaMessage.IsVisible = false;
		_ctx.NotifyButtonsChanged();

		if (!_ctx.State.Platform.NeedsApktool) {
			return;
		}

		var available = await JavaCheck.IsAvailableAsync();

		if (id != _javaCheckId) {
			return;   // the platform changed while the check was running
		}

		_javaAvailable = available;
		JavaMessage.IsVisible = !available;
		_ctx.NotifyButtonsChanged();
	}
}