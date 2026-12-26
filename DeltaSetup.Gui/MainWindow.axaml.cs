using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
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

        if (page.BlocksClosing) {
            GreyOutCloseButton();
        }
    }

    // Windows can grey out the title bar's X. Elsewhere it stays clickable, and OnClosing ignores it.
    private void GreyOutCloseButton() {
        if (OperatingSystem.IsWindows() && TryGetPlatformHandle() is { } handle) {
            const uint closeCommand = 0xF060;  // SC_CLOSE
            const uint grayed = 0x0001;        // MF_GRAYED, with MF_BYCOMMAND (0)
            EnableMenuItem(GetSystemMenu(handle.Handle, false), closeCommand, grayed);
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr window, bool revert);

    [DllImport("user32.dll")]
    private static extern bool EnableMenuItem(IntPtr menu, uint item, uint flags);
    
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

        // Finish and a confirmed exit may simply close.
        if (_closeConfirmed) {
            return;
        }

        // After a successful install the title bar's X does nothing.
        if (CurrentPage.BlocksClosing) {
            e.Cancel = e.CloseReason == WindowCloseReason.WindowClosing;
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

        // The install may have finished while the question was open.
        if (CurrentPage.BlocksClosing) {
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