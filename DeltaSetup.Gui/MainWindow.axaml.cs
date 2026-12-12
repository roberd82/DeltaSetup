using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DeltaSetup.Gui.Pages;

namespace DeltaSetup.Gui;

public partial class MainWindow : Window
{
	private readonly List<IWizardPage> _pages;
	private int _index;

	public MainWindow()
	{
		InitializeComponent();

		_pages = [
			new WelcomePage(),
			new OptionsPage(),
			new GamePathPage(),
			new ProgressPage(),
			new FinishPage()
		];

		ShowPage(0);
	}

	private void ShowPage(int index)
	{
		_index = index;
		IWizardPage page = _pages[_index];
		PageHost.Content = page;

		TitleText.Text = page.Title;
		SubtitleText.Text = page.Subtitle;

		bool banner = page.UsesBanner;
		BannerImage.IsVisible = banner;
		HeaderPanel.IsVisible = !banner;
		HeaderSeparator.IsVisible = !banner;
		FooterLabel.IsVisible = !banner;
		FooterBranding.Margin = banner ? new Thickness(0) : new Thickness(12, 0);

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
		}
		else
		{
			ShowPage(_index + 1);
		}
	}

	private void OnCancel(object? sender, RoutedEventArgs e)
	{
		Close();
	}
}