using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DeltaSetup.Core;
using DeltaSetup.Gui.Dialogs;

namespace DeltaSetup.Gui.Pages;

public partial class GamePathPage : UserControl, IWizardPage
{
    private readonly WizardContext _ctx;

    public string Title => Strings.GamePathTitle;
    public string Subtitle => Strings.GamePathSubtitle;
    public string NextText => Strings.InstallButton;
    
    public string? ExtraButtonText => IsGamePathValid() ? Strings.AdvancedButton : null;

    public async Task OnExtraButtonAsync()
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            var state = _ctx.State;
            state.SetPresentChapters(GameChapters.Detect(state.Platform, state.GamePath));
            await AdvancedDialog.ShowAsync(owner, state);
        }
    }

    // Only valid paths are detected, so typing through a broken path doesn't wipe the selection.
    
    private bool IsGamePathValid() {
        return GameValidator.IsValidGameFolder(_ctx.State.Platform, _ctx.State.GamePath);
    }

    public bool NextEnabled {
        get {
            var state = _ctx.State;
            return IsGamePathValid()
                   && (!state.Platform.NeedsOutputPath || !string.IsNullOrWhiteSpace(state.OutputPath));
        }
    }

    public GamePathPage() : this(new WizardContext())
    {
    }

    public GamePathPage(WizardContext ctx)
    {
        _ctx = ctx;
        InitializeComponent();
        
        GameGroup.Header = Strings.GameFolderHeader;
        OutputGroup.Header = Strings.OutputFolderHeader;
        BrowseGameButton.Content = Strings.Browse;
        BrowseOutputButton.Content = Strings.Browse;
    }

    public void OnShown()
    {
        var state = _ctx.State;
        
        InstructionText.Text = Strings.GamePathInstructions(state.Platform.Id) + "\n" 
            + Strings.TypicalPathPrefix + Strings.TypicalGamePath;

        OutputGroup.IsVisible = state.Platform.NeedsOutputPath;

        if (state.Platform.RequiresGamePath && !GameValidator.IsWindowsGameFolder(state.GamePath))
        {
            var found = GameLocator.Find();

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

    private void UpdateStatus() {
        var state = _ctx.State;

        if (IsGamePathValid()) {
            StatusText.Text = "";
        } else if (string.IsNullOrWhiteSpace(state.GamePath)) {
            // Only Windows searches automatically, so "not found" only makes sense there.
            StatusText.Text = state.Platform.RequiresGamePath ? Strings.GameNotFound : "";
        } else {
            StatusText.Text = Strings.GameFolderInvalid;
        }
    }

    private void OnGamePathChanged(object? sender, TextChangedEventArgs e)
    {
        _ctx.State.GamePath = (GamePathBox.Text ?? "").Trim();
        if (IsGamePathValid())
        {
            _ctx.State.SetValidGamePath(_ctx.State.GamePath);
        }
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
        var path = await PickFolderAsync(Strings.GamePathTitle);

        if (path != null)
        {
            GamePathBox.Text = path;
        }
    }

    private async void OnBrowseOutput(object? sender, RoutedEventArgs e)
    {
        var path = await PickFolderAsync(Strings.OutputFolderHeader);

        if (path != null)
        {
            OutputPathBox.Text = path;
        }
    }

    private async Task<string?> PickFolderAsync(string title)
    {
        var top = TopLevel.GetTopLevel(this);

        if (top == null)
        {
            return null;
        }

        var folders = await top.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false
            });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}