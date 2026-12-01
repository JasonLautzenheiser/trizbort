using Trizbort.Avalonia.Localisation;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Trizbort.Domain.Application;
using Trizbort.Domain.Recovery;

namespace Trizbort.Avalonia.Services;

/// <summary>
///   Turns unexpected exceptions into: a recovery copy written immediately, a crash log, and (for UI-thread errors) a
///   message instead of a silent crash (ticket 135). Everything here is best effort and never throws.
/// </summary>
public static class CrashReporter
{
    private static bool _installed;
    private static Func<Window?> _getOwner = () => null;
    private static IDialogService? _dialogs;

    /// <summary>Hooks the three global handlers. Safe to call once at start-up.</summary>
    public static void Install(IDialogService? dialogs, Func<Window?> getOwner)
    {
        _dialogs = dialogs;
        _getOwner = getOwner;
        if (_installed) return;
        _installed = true;

        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            ReportUiThreadError(e.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Capture(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Capture(e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>
    ///   Keeps the work if it can and logs the exception. Never throws. <paramref name="onUiThread" /> says whether
    ///   this is the UI thread; by default the dispatcher is asked (tests say so explicitly, because the headless
    ///   test platform answers yes on every thread on some systems).
    /// </summary>
    public static CrashCapture Capture(Exception exception, bool? onUiThread = null)
    {
        var service = RecoveryService.Current;
        var work = KeepWork(service, onUiThread);
        var logPath = RecoveryStore.WriteCrashLog(exception, service?.AppVersion ?? string.Empty);
        return new CrashCapture(logPath, work);
    }

    /// <summary>How long a crash on another thread waits for the UI thread to copy the map.</summary>
    public static TimeSpan UiThreadWait { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    ///   Runs work on the UI thread and waits up to the given time; null if it didn't finish. Test hook: replaced to
    ///   act out a UI thread that is stuck, which a test can't arrange the same way on every platform.
    /// </summary>
    public static Func<Func<bool>, TimeSpan, bool?> RunOnUiThread { get; set; } = RunOnUiThreadAndWait;

    private static bool? RunOnUiThreadAndWait(Func<bool> work, TimeSpan wait)
    {
        var task = Dispatcher.UIThread.InvokeAsync(work).GetTask();
        return task.Wait(wait) ? task.Result : null;
    }

    private static UnsavedWork KeepWork(RecoveryService? service, bool? onUiThread)
    {
        try
        {
            var project = Project.Current;
            if (project == null || !project.IsDirty) return UnsavedWork.None;
            if (service == null) return UnsavedWork.NotKept;

            if (onUiThread ?? Dispatcher.UIThread.CheckAccess())
                return service.WriteNow(false) ? UnsavedWork.Kept : UnsavedWork.NotKept;

            // The map is edited on the UI thread, so the copy is made there. If the UI thread can't do it in time,
            // the last copy written stays as it is rather than being replaced by one read mid-edit.
            return RunOnUiThread(() => service.WriteNow(false), UiThreadWait) == true
                ? UnsavedWork.Kept
                : UnsavedWork.NotKept;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Recovery on crash failed: {ex.Message}");
            return UnsavedWork.NotKept;
        }
    }

    public static string BuildMessage(CrashCapture capture)
    {
        // The .NET message is only in the log: it means nothing to the player.
        const string issues = "https://github.com/leeoades/trizbort/issues";
        var message = Strings.Text("crash.somethingWentWrongAndCouldnt", "Something went wrong and {0} couldn't finish what it was doing.", AppInfo.ProductName);
        message += capture.Work switch
        {
            UnsavedWork.Kept => Strings.Get("crash.aCopyOfYourUnsaved", " A copy of your unsaved changes has been kept."),
            UnsavedWork.NotKept => Strings.Get("crash.pleaseSaveYourMapNow", " Please save your map now."),
            _ => string.Empty
        };
        if (capture.LogPath != null)
            message += Strings.Text("crash.theDetailsAreSavedIn", "\n\nThe details are saved in:\n{0}\n\nPlease send that file to {1} so it can be fixed.", capture.LogPath, issues);
        return message;
    }

    /// <summary>The error path for UI-thread exceptions and for failed commands: capture, tell the user, carry on.</summary>
    public static void ReportUiThreadError(Exception exception)
    {
        try
        {
            ShowMessage(BuildMessage(Capture(exception)));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Reporting an error failed: {ex.Message}");
        }
    }

    /// <summary>Test hook: replaces how the message is shown.</summary>
    public static Action<string>? MessageSink { get; set; }

    private static void ShowMessage(string message)
    {
        if (MessageSink != null)
        {
            MessageSink(message);
            return;
        }

        var dialogs = _dialogs;
        if (dialogs == null) return;
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                _ = dialogs.ShowMessageAsync(_getOwner(), AppInfo.ProductName, message);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Could not show the error message: {ex.Message}");
            }
        });
    }
}

/// <summary>What happened to the player's unsaved changes when something went wrong.</summary>
public enum UnsavedWork
{
    /// <summary>There were none.</summary>
    None,

    /// <summary>A recovery copy was written just now.</summary>
    Kept,

    /// <summary>There are unsaved changes and no fresh copy could be written (recovery off, or the write failed).</summary>
    NotKept
}

/// <summary>The result of <see cref="CrashReporter.Capture" />: the crash log (null if it couldn't be written) and the work.</summary>
public readonly record struct CrashCapture(string? LogPath, UnsavedWork Work);
