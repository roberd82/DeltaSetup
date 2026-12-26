using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DeltaSetup.Core;
using DeltaSetup.Gui.Dialogs;

namespace DeltaSetup.Gui.Pages;

public partial class ProgressPage : UserControl, IWizardPage {
    private enum RunState { Idle, Running, Failed, Completed }

    private readonly WizardContext _ctx;
    private readonly StringBuilder _log = new();
    // Redrawing the log costs more the longer it gets, so it happens a few times a second at most.
    private readonly DispatcherTimer _logTimer = new(DispatcherPriority.Normal) {
        Interval = TimeSpan.FromMilliseconds(100)
    };
    private CancellationTokenSource? _cts;
    private Task _runTask = Task.CompletedTask;
    private RunState _runState = RunState.Idle;
    private InstallStep _step = InstallStep.Downloading;
    private string? _openLogPath;   // set only after a failure that left a log

    public ProgressPage() : this(new WizardContext()) {
    }

    public ProgressPage(WizardContext ctx) {
        _ctx = ctx;
        InitializeComponent();
        _logTimer.Tick += (_, _) => ShowLog();
    }

    public string Title => _runState switch {
        RunState.Failed => Strings.InstallFailedTitle,
        RunState.Completed => Strings.InstallCompleteTitle,
        _ => Strings.ProgressTitle
    };

    public string Subtitle => _runState switch {
        RunState.Failed => Strings.InstallFailedSubtitle,
        RunState.Completed => Strings.InstallCompleteSubtitle,
        _ => Strings.ProgressSubtitle
    };

    public bool BackEnabled => _runState is not (RunState.Running or RunState.Completed);
    public bool NextEnabled => _runState == RunState.Completed;
    public bool CancelEnabled => _runState != RunState.Completed && (_runState != RunState.Running || CanInterrupt);
    public bool BlocksClosing => _runState == RunState.Completed;

    public bool IsBusy => _runState == RunState.Running;
    public bool CanInterrupt => _step is not (InstallStep.Patching or InstallStep.Restoring);

    public string? ExtraButtonText => _openLogPath == null ? null : Strings.OpenLogButton;

    public async Task OnExtraButtonAsync() {
        if (_openLogPath is not { } path || TopLevel.GetTopLevel(this) is not Window owner) {
            return;
        }

        if (!await owner.Launcher.LaunchFileInfoAsync(new FileInfo(path))) {
            await MessageDialog.ShowAsync(owner, Strings.OpenLogFailed(path));
        }
    }

    public Task StopAsync() {
        _cts?.Cancel();
        return _runTask;
    }

    public void OnShown() {
        if (_runState is RunState.Idle or RunState.Failed) {
            _runTask = Errors.RunAsync(RunAsync);
        }
    }

    private async Task RunAsync() {
        _logTimer.Stop();
        _log.Clear();
        LogText.Text = "";
        ErrorText.Text = "";
        ErrorScroll.IsVisible = false;
        _openLogPath = null;
        StatusText.Text = "";
        Bar.IsIndeterminate = true;
        _step = InstallStep.Downloading;
        _runState = RunState.Running;
        _ctx.NotifyButtonsChanged();

        _cts = new CancellationTokenSource();
        string? error;
        Exception? exception = null;
        string? patcherLog = null;

        try {
            var owner = (Window)TopLevel.GetTopLevel(this)!;
            var installer = new Installer(new InstallEnvironment(owner));

            // Progress<T> created here reports back on the UI thread.
            var result = await installer.RunAsync(_ctx.State,
                new Progress<InstallProgress>(OnProgress),
                new Progress<string>(AppendLog),
                _cts.Token);

            // Cancel on the restore question: back to the game path, with nothing changed.
            if (result.Failure == InstallFailure.RestoreCancelled) {
                _runState = RunState.Idle;
                _ctx.GoBack?.Invoke();
                return;
            }

            patcherLog = result.LogPath;
            error = result.Succeeded ? null : Strings.DescribeFailure(result);

            if (result.Failure == InstallFailure.ApktoolMissing && InstallEnvironment.IsTranslocated) {
                error += "\n\n" + Strings.Translocated;
            }
        } catch (OperationCanceledException) {
            _runState = RunState.Idle;      // cancelled by the user; the window is closing
            _ctx.NotifyButtonsChanged();
            return;
        } catch (Exception ex) {
            error = Strings.InstallError + ex.Message;
            exception = ex;
        }

        if (error == null) {
            // Stay here, with the log visible, until the user clicks Next.
            _runState = RunState.Completed;
            ShowLog();
            StatusText.Text = Strings.ProgressCompleted;
            Bar.IsIndeterminate = false;
            Bar.Value = 100;
            _ctx.NotifyButtonsChanged();
            return;
        }

        _runState = RunState.Failed;
        ShowLog();

        if (Errors.Log($"{error}\n{exception}\n{_log}")) {
            error += "\n\n" + Strings.InstallerLogSaved(Errors.LogPath);
            _openLogPath = Errors.LogPath;
        }

        // The patcher's own log says more about a failed patch than the installer's.
        _openLogPath = patcherLog ?? _openLogPath;

        StatusText.Text = "";
        Bar.IsIndeterminate = false;
        Bar.Value = 0;
        ErrorText.Text = error;
        ErrorScroll.IsVisible = true;
        _ctx.NotifyButtonsChanged();
    }

    private void OnProgress(InstallProgress progress) {
        // Reports arrive asynchronously; a late one must not replace the final status.
        if (_runState != RunState.Running) {
            return;
        }

        if (progress.Step != _step) {
            _step = progress.Step;
            _ctx.NotifyButtonsChanged();    // Cancel becomes unavailable once patching starts
        }

        StatusText.Text = Strings.ProgressText(progress);

        if (progress.Fraction is { } fraction) {
            Bar.IsIndeterminate = false;
            Bar.Value = fraction * 100;
        } else {
            Bar.IsIndeterminate = true;
        }
    }

    private void AppendLog(string line) {
        _log.AppendLine(line);

        if (!_logTimer.IsEnabled) {
            _logTimer.Start();
        }
    }

    private void ShowLog() {
        _logTimer.Stop();
        LogText.Text = _log.ToString();
        Dispatcher.UIThread.Post(() => LogScroll.ScrollToEnd(), DispatcherPriority.Background);
    }
}
