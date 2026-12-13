using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DeltaSetup.Core;

namespace DeltaSetup.Gui.Pages;

public partial class GamePathPage : UserControl, IWizardPage
{
    private readonly WizardContext _ctx;

    public string Title => Strings.GamePathTitle;
    public string Subtitle => Strings.GamePathSubtitle;
    public string NextText => "Install";

    public bool NextEnabled
    {
        get
        {
            WizardState state = _ctx.State;

            if (state.Platform.RequiresGamePath)
            {
                if (!GameValidator.IsFullGameFolder(state.GamePath))
                {
                    return false;
                }
            }
            else if (!Directory.Exists(state.GamePath))
            {
                return false;
            }

            if (state.Platform.NeedsOutputPath && string.IsNullOrWhiteSpace(state.OutputPath))
            {
                return false;
            }

            return true;
        }
    }

    public GamePathPage() : this(new WizardContext())
    {
    }

    public GamePathPage(WizardContext ctx)
    {
        _ctx = ctx;
        InitializeComponent();

        InstructionText.Text = Strings.GamePathInstructions + "\n"
                                                            + Strings.TypicalPathPrefix + Strings.TypicalGamePath;
        GameGroup.Header = Strings.GameFolderHeader;
        OutputGroup.Header = Strings.OutputFolderHeader;
        BrowseGameButton.Content = Strings.Browse;
        BrowseOutputButton.Content = Strings.Browse;
    }

    public void OnShown()
    {
        WizardState state = _ctx.State;

        OutputGroup.IsVisible = state.Platform.NeedsOutputPath;

        if (state.Platform.RequiresGamePath && !GameValidator.IsFullGameFolder(state.GamePath))
        {
            string? found = GameLocator.Find();

            if (found != null)
            {
                state.GamePath = found;
            }
        }

        GamePathBox.Text = state.GamePath;
        OutputPathBox.Text = state.OutputPath;
        UpdateStatus();
        // Deferred: the page may not be attached to the window yet when OnShown runs.
        Dispatcher.UIThread.Post(() =>
        {
            GamePathBox.Focus();
            GamePathBox.SelectAll();
        });
    }

    private void UpdateStatus()
    {
        WizardState state = _ctx.State;
        string message = "";

        if (state.Platform.RequiresGamePath && !GameValidator.IsFullGameFolder(state.GamePath))
        {
            message = string.IsNullOrWhiteSpace(state.GamePath)
                ? Strings.GameNotFound
                : Strings.GameFolderInvalid;
        }

        StatusText.Text = message;
    }

    private void OnGamePathChanged(object? sender, TextChangedEventArgs e)
    {
        _ctx.State.GamePath = (GamePathBox.Text ?? "").Trim();
        UpdateStatus();
        _ctx.NotifyButtonsChanged();
    }

    private void OnOutputPathChanged(object? sender, TextChangedEventArgs e)
    {
        _ctx.State.OutputPath = (OutputPathBox.Text ?? "").Trim();
        _ctx.NotifyButtonsChanged();
    }

    private async void OnBrowseGame(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFolderAsync(Strings.GamePathTitle);

        if (path != null)
        {
            GamePathBox.Text = path;
        }
    }

    private async void OnBrowseOutput(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFolderAsync(Strings.OutputFolderHeader);

        if (path != null)
        {
            OutputPathBox.Text = path;
        }
    }

    private async Task<string?> PickFolderAsync(string title)
    {
        TopLevel? top = TopLevel.GetTopLevel(this);

        if (top == null)
        {
            return null;
        }

        IReadOnlyList<IStorageFolder> folders = await top.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false
            });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}