using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DeltaSetup.Gui.Dialogs;

namespace DeltaSetup.Gui;

// The installer's log, and what happens to exceptions nothing else handles.
internal static class Errors {
    public static string LogPath { get; } = Path.Join(Path.GetTempPath(), "DeltaSetup-installer-log.txt");

    private static bool _showing;

    // False when the log can't be written.
    public static bool Log(string text) {
        try {
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}{Environment.NewLine}{Environment.NewLine}");
            return true;
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            return false;
        }
    }

    // The safety net for whatever RunAsync doesn't cover. Call once, on the UI thread.
    public static void Attach() {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"{e.ExceptionObject}");
        TaskScheduler.UnobservedTaskException += (_, e) => Log($"{e.Exception}");

        Dispatcher.UIThread.UnhandledException += (sender, e) => {
            // Without a window there is nothing to keep running; the handler above logs the crash.
            if (MainWindow is not { IsVisible: true }) {
                return;
            }

            e.Handled = true;
            _ = ReportAsync(e.Exception);
        };
    }

    // For async void event handlers and tasks nobody awaits.
    public static async Task RunAsync(Func<Task> action) {
        try {
            await action();
        } catch (OperationCanceledException) {
            // cancelled on purpose
        } catch (Exception ex) {
            await ReportAsync(ex);
        }
    }

    private static Window? MainWindow =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    private static async Task ReportAsync(Exception exception) {
        var logged = Log(exception.ToString());

        // One dialog at a time: a failure that repeats must not bury the screen in them.
        if (_showing || MainWindow is not { } owner) {
            return;
        }

        _showing = true;

        try {
            await MessageDialog.ShowAsync(owner, Strings.UnexpectedError(exception.Message, logged ? LogPath : null));
        } catch (Exception ex) {
            Log(ex.ToString());
        } finally {
            _showing = false;
        }
    }
}
