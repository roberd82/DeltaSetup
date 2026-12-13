using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DeltaSetup.Gui.Pages;

#if DEBUG
using Avalonia.Input;
using Avalonia.Styling;
#endif

namespace DeltaSetup.Gui;

public partial class MainWindow : Window
{
	private readonly WizardContext _context = new WizardContext();
	private readonly List<IWizardPage> _pages;
	private int _index;

	public MainWindow()
	{
		InitializeComponent();
		
		Title = Strings.AppName;
		FooterLabel.Text = Strings.AppName;
		BackButton.Content = Strings.BackButton;
		CancelButton.Content = Strings.CancelButton;

		_pages = [
			new WelcomePage(),
			new OptionsPage(_context),
			new GamePathPage(_context),
			new ProgressPage(),
			new FinishPage()
		];

		_context.ButtonsChanged += UpdateButtons;
		ShowPage(0);
#if DEBUG
		KeyDown += (sender, e) =>
		{
			if (e.Key == Key.F11 && Application.Current != null)
			{
				Application.Current.RequestedThemeVariant =
					ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
				e.Handled = true;
			}
		};
#endif
	}

	private IWizardPage CurrentPage => _pages[_index];

	private void ShowPage(int index)
	{
		_index = index;
		var page = CurrentPage;
		PageHost.Content = page;

		TitleText.Text = page.Title;
		SubtitleText.Text = page.Subtitle;

		var banner = page.UsesBanner;
		BannerImage.IsVisible = banner;
		HeaderPanel.IsVisible = !banner;
		HeaderSeparator.IsVisible = !banner;
		MainArea.Classes.Set("banner", banner);
		FooterLabel.IsVisible = !banner;
		FooterBranding.Margin = banner ? new Thickness(0) : new Thickness(12, 0);

		page.OnShown();
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		var page = CurrentPage;

		BackButton.IsVisible = page.ShowBack;
		BackButton.IsEnabled = page.BackEnabled;
		NextButton.Content = page.NextText;
		NextButton.IsEnabled = page.NextEnabled;
		CancelButton.IsEnabled = page.CancelEnabled;
	}

	private void OnBack(object? sender, RoutedEventArgs e)
	{
		if (_index > 0)
		{
			ShowPage(_index - 1);
		}
	}

	private void OnNext(object? sender, RoutedEventArgs e)
	{
		if (_index == _pages.Count - 1)
		{
			Close();
			return;
		}

		ShowPage(_index + 1);
	}

	private void OnCancel(object? sender, RoutedEventArgs e)
	{
		Close();
	}
}