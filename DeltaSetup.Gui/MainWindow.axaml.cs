using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using DeltaSetup.Gui.Dialogs;
using DeltaSetup.Gui.Pages;

namespace DeltaSetup.Gui;

public partial class MainWindow : Window {
    private readonly WizardContext _context = new();
    private readonly List<IWizardPage> _pages;
    private int _index;
    private bool _closeConfirmed;

    public MainWindow() {
        InitializeComponent();

        Title = Strings.AppName;
        FooterLabel.Text = Strings.AppName;
        BackButton.Content = Strings.BackButton;
        CancelButton.Content = Strings.CancelButton;

        _pages = [
            new WelcomePage(),
            new OptionsPage(_context),
            new GamePathPage(_context),
            new ProgressPage(_context),
            new FinishPage()
        ];

        _context.ButtonsChanged += UpdateChrome;
        _context.GoNext = () => ShowPage(_index + 1);
        _context.GoBack = () => ShowPage(_index - 1);

#if DEBUG
        KeyDown += (sender, e) => {
            if (e.Key == Key.F11 && Application.Current != null) {
                Application.Current.RequestedThemeVariant =
                    ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
                e.Handled = true;
            }
        };
#endif

        ShowPage(0);
    }

    private IWizardPage CurrentPage => _pages[_index];

    private void ShowPage(int index) {
        _index = index;
        var page = CurrentPage;
        PageHost.Content = page;

        var banner = page.UsesBanner;
        BannerImage.IsVisible = banner;
        HeaderPanel.IsVisible = !banner;
        HeaderSeparator.IsVisible = !banner;
        FooterLabel.IsVisible = !banner;
        FooterBranding.Margin = banner ? new Thickness(0) : new Thickness(12, 0);
        MainArea.Classes.Set("banner", banner);

        page.OnShown();
        UpdateChrome();
    }

    // Title, subtitle and buttons all come from the current page, and can change while it is shown.
    private void UpdateChrome() {
        var page = CurrentPage;

        TitleText.Text = page.Title;
        SubtitleText.Text = page.Subtitle;

        BackButton.IsVisible = page.ShowBack;
        BackButton.IsEnabled = page.BackEnabled;
        NextButton.Content = page.NextText;
        NextButton.IsEnabled = page.NextEnabled;
        CancelButton.IsEnabled = page.CancelEnabled;
        
        ExtraButton.Content = page.ExtraButtonText;
        ExtraButton.IsVisible = page.ExtraButtonText != null;
    }
    
    private async void OnExtra(object? sender, RoutedEventArgs e) {
        await Errors.RunAsync(() => CurrentPage.OnExtraButtonAsync());
    }

    private void OnBack(object? sender, RoutedEventArgs e) {
        if (_index > 0) {
            ShowPage(_index - 1);
        }
    }

    private void OnNext(object? sender, RoutedEventArgs e) {
        if (_index == _pages.Count - 1) {
            _closeConfirmed = true;
            Close();
            return;
        }

        ShowPage(_index + 1);
    }

    private async void OnCancel(object? sender, RoutedEventArgs e) {
        await Errors.RunAsync(CloseIfConfirmedAsync);
    }

    private async Task CloseIfConfirmedAsync() {
        if (await ConfirmExitAsync()) {
            _closeConfirmed = true;
            Close();
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e) {
        base.OnClosing(e);

        // The finish page (and a confirmed exit) may simply close.
        if (_closeConfirmed || CurrentPage is FinishPage) {
            return;
        }

        e.Cancel = true;
        await Errors.RunAsync(CloseIfConfirmedAsync);
    }

    // Asks before leaving, and stops a running install first. True means the window may close.
    private async Task<bool> ConfirmExitAsync() {
        var page = CurrentPage;

        if (page.IsBusy && !page.CanInterrupt) {
            await MessageDialog.ShowAsync(this, Strings.WaitForPatch);
            return false;
        }

        if (!await MessageDialog.AskAsync(this, Strings.ExitQuestion)) {
            return false;
        }

        // The patcher may have started while the question was open.
        if (page.IsBusy && !page.CanInterrupt) {
            await MessageDialog.ShowAsync(this, Strings.WaitForPatch);
            return false;
        }

        await page.StopAsync();
        return true;
    }
}