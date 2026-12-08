using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace ATLAS.Desktop;

public partial class App : Application
{
    private static readonly string LogFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ATLAS",
        "Logs",
        "desktop-startup.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        base.OnStartup(e);

        try
        {
            WriteLog("Starting ATLAS Desktop.");

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();

            WriteLog("Main window displayed successfully.");
        }
        catch (Exception exception)
        {
            WriteException("Desktop startup failed.", exception);
            ShowStartupError(exception);
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        WriteException("Unhandled dispatcher exception.", e.Exception);

        MessageBox.Show(
            $"ATLAS Desktop encountered an unexpected error.\n\n{e.Exception.Message}\n\nDetails were written to:\n{LogFilePath}",
            "ATLAS Desktop",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    private static void OnUnhandledException(
        object sender,
        UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            WriteException("Unhandled application exception.", exception);
        }
        else
        {
            WriteLog($"Unhandled non-exception object: {e.ExceptionObject}");
        }
    }

    private static void OnUnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs e)
    {
        WriteException("Unobserved task exception.", e.Exception);
        e.SetObserved();
    }

    private static void ShowStartupError(Exception exception)
    {
        MessageBox.Show(
            $"ATLAS Desktop could not open.\n\n{exception.Message}\n\nA diagnostic log was saved to:\n{LogFilePath}",
            "ATLAS Desktop startup error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static void WriteException(string title, Exception exception)
    {
        WriteLog($"{title}{Environment.NewLine}{exception}");
    }

    private static void WriteLog(string message)
    {
        try
        {
            var directory = Path.GetDirectoryName(LogFilePath)!;
            Directory.CreateDirectory(directory);

            File.AppendAllText(
                LogFilePath,
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] {message}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Diagnostics must never prevent the desktop application from starting.
        }
    }
}