using System.IO;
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
    // Checking a folder reads the disk, so the answer is kept until the path or platform changes.
    private bool _gameValid;
    private bool _searching;
    private int _searchId;

    public string Title => Strings.GamePathTitle;
    public string Subtitle => Strings.GamePathSubtitle;
    public string NextText => Strings.InstallButton;
    
    public string? ExtraButtonText => _gameValid ? Strings.AdvancedButton : null;

    public async Task OnExtraButtonAsync()
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            var state = _ctx.State;
            try
            {
                state.DetectPresentChapters();
            }
            catch (FileNotFoundException)
            {
                await MessageDialog.ShowAsync(owner, Strings.GameFolderInvalid);
                return;
            }

            await AdvancedDialog.ShowAsync(owner, state);
        }
    }

    // Only valid paths are detected, so typing through a broken path doesn't wipe the selection.
    
    private void Validate() {
        _gameValid = GameValidator.IsValidGameFolder(_ctx.State.Platform, _ctx.State.GamePath);
    }

    public bool NextEnabled {
        get {
            var state = _ctx.State;
            return _gameValid
                   && (!state.Platform.NeedsOutputPath || Path.IsPathFullyQualified(state.OutputPath) || state.OutputPath == "");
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
        OutputDefaultDescription.Text = Strings.OutputDefaultDescription;
        BrowseGameButton.Content = Strings.Browse;
        BrowseOutputButton.Content = Strings.Browse;
    }

    public void OnShown()
    {
        var state = _ctx.State;
        
        InstructionText.Text = Strings.GamePathInstructions(state.Platform.Kind) + "\n" 
            + Strings.TypicalPathPrefix + Strings.TypicalGamePath + "\n\n"
            + Strings.RecommendedFreeSpace;

        OutputGroup.IsVisible = state.Platform.NeedsOutputPath;
        OutputDefaultDescription.IsVisible = OutputGroup.IsVisible;

        Validate();
        GamePathBox.Text = state.GamePath;
        OutputPathBox.Text = state.OutputPath;
        UpdateStatus();

        if (!_gameValid)
        {
            _ = Errors.RunAsync(FindGameAsync);
        }

        // Deferred: the page may not be attached to the window yet when OnShown runs.
        Dispatcher.UIThread.Post(() =>
        {
            GamePathBox.Focus();
            GamePathBox.SelectAll();
        });
    }

    // Looking through drives can take seconds, so it happens off the UI thread.
    private async Task FindGameAsync()
    {
        var id = ++_searchId;
        var platform = _ctx.State.Platform;
        var before = _ctx.State.GamePath;
        string? found;

        _searching = true;
        UpdateStatus();

        try
        {
            found = await Task.Run(() => GameLocator.Find(platform));
        }
        finally
        {
            if (id == _searchId)
            {
                _searching = false;
            }
        }

        if (id != _searchId)
        {
            return;   // a newer search has taken over
        }

        // Never overwrite something typed or picked while the search was running.
        if (found != null && _ctx.State.Platform == platform && _ctx.State.GamePath == before)
        {
            GamePathBox.Text = found;
        }
        else
        {
            UpdateStatus();
        }
    }

    private void UpdateStatus() {
        var state = _ctx.State;

        if (_gameValid) {
            StatusText.Text = "";
        } else if (string.IsNullOrWhiteSpace(state.GamePath)) {
            StatusText.Text = _searching ? Strings.SearchingForGame : Strings.GameNotFound;
        } else if (!Path.IsPathFullyQualified(state.GamePath)) {
            StatusText.Text = Strings.PathNotAbsolute;
        } else {
            StatusText.Text = Strings.GameFolderInvalid;
        }

        var relativeOutput = state.Platform.NeedsOutputPath
                             && !string.IsNullOrWhiteSpace(state.OutputPath)
                             && !Path.IsPathFullyQualified(state.OutputPath);
        OutputStatusText.Text = relativeOutput ? Strings.PathNotAbsolute : "";
    }

    private void OnGamePathChanged(object? sender, TextChangedEventArgs e)
    {
        _ctx.State.GamePath = FsUtil.Normalize(GamePathBox.Text ?? "");
        Validate();

        if (_gameValid)
        {
            _ctx.State.SetValidGamePath(_ctx.State.GamePath);
        }
        UpdateStatus();
        _ctx.NotifyButtonsChanged();
    }

    private void OnOutputPathChanged(object? sender, TextChangedEventArgs e)
    {
        _ctx.State.OutputPath = FsUtil.Normalize(OutputPathBox.Text ?? "");
        UpdateStatus();
        _ctx.NotifyButtonsChanged();
    }

    private async void OnBrowseGame(object? sender, RoutedEventArgs e)
    {
        await Errors.RunAsync(() => BrowseAsync(Strings.GamePathTitle, GamePathBox));
    }

    private async void OnBrowseOutput(object? sender, RoutedEventArgs e)
    {
        await Errors.RunAsync(() => BrowseAsync(Strings.OutputFolderHeader, OutputPathBox));
    }

    private async Task BrowseAsync(string title, TextBox box)
    {
        var path = await PickFolderAsync(title);

        if (path != null)
        {
            box.Text = path;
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