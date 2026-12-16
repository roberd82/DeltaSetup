using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using DeltaSetup.Core;

namespace DeltaSetup.Gui.Pages;

public partial class ProgressPage : UserControl, IWizardPage {
    private enum RunState { Idle, Running, Failed }

    private readonly WizardContext _ctx;
    private readonly StringBuilder _log = new();
    private CancellationTokenSource? _cts;
    private Task _runTask = Task.CompletedTask;
    private RunState _runState = RunState.Idle;
    private InstallStep _step = InstallStep.Downloading;

    public ProgressPage() : this(new WizardContext()) {
    }

    public ProgressPage(WizardContext ctx) {
        _ctx = ctx;
        InitializeComponent();
    }

    public string Title => _runState == RunState.Failed ? Strings.InstallFailedTitle : Strings.ProgressTitle;
    public string Subtitle => _runState == RunState.Failed ? Strings.InstallFailedSubtitle : Strings.ProgressSubtitle;

    public bool BackEnabled => _runState != RunState.Running;
    public bool NextEnabled => false;
    public bool CancelEnabled => _runState != RunState.Running || CanInterrupt;

    public bool IsBusy => _runState == RunState.Running;
    public bool CanInterrupt => _step is not (InstallStep.Patching or InstallStep.Restoring);

    public Task StopAsync() {
        _cts?.Cancel();
        return _runTask;
    }

    public void OnShown() {
        if (_runState != RunState.Running) {
            _runTask = RunAsync();
        }
    }

    private async Task RunAsync() {
        _log.Clear();
        LogText.Text = "";
        ErrorText.Text = "";
        ErrorText.IsVisible = false;
        StatusText.Text = "";
        Bar.IsIndeterminate = true;
        _step = InstallStep.Downloading;
        _runState = RunState.Running;
        _ctx.NotifyButtonsChanged();

        _cts = new CancellationTokenSource();
        string? error;

        try {
            var owner = (Window)TopLevel.GetTopLevel(this)!;
            var installer = new Installer(new InstallEnvironment(owner));

            // Progress<T> created here reports back on the UI thread.
            var result = await installer.RunAsync(_ctx.State,
                new Progress<InstallProgress>(OnProgress),
                new Progress<string>(AppendLog),
                _cts.Token);

            error = result.Succeeded ? null : Strings.DescribeFailure(result);
        } catch (OperationCanceledException) {
            _runState = RunState.Idle;      // cancelled by the user; the window is closing
            _ctx.NotifyButtonsChanged();
            return;
        } catch (Exception ex) {
            error = Strings.InstallError + ex.Message;
        }

        if (error == null) {
            _runState = RunState.Idle;
            _ctx.GoNext?.Invoke();
            return;
        }

        _runState = RunState.Failed;
        StatusText.Text = "";
        Bar.IsIndeterminate = false;
        Bar.Value = 0;
        ErrorText.Text = error;
        ErrorText.IsVisible = true;
        _ctx.NotifyButtonsChanged();
    }

    private void OnProgress(InstallProgress progress) {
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
        LogText.Text = _log.ToString();
        Dispatcher.UIThread.Post(() => LogScroll.ScrollToEnd(), DispatcherPriority.Background);
    }
}