using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Tetris.Wpf;

/// <summary>
/// WPF 应用程序入口，负责注册全局未捕获异常兜底机制，确保极端异常下不静默闪退。
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        base.OnStartup(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        TryWriteErrorLog("UI线程异常", e.Exception);
        MessageBox.Show(
            $"程序捕获到意外异常并已安全拦截，对局不会闪退：\n{e.Exception.Message}",
            "Tetris .NET 10 异常保护",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            TryWriteErrorLog("应用程序域异常", ex);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        TryWriteErrorLog("后台任务未观察异常", e.Exception);
        e.SetObserved();
    }

    private static void TryWriteErrorLog(string source, Exception ex)
    {
        try
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TetrisDotNet10");
            Directory.CreateDirectory(logDir);
            string logPath = Path.Combine(logDir, "error.log");
            string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {ex}{Environment.NewLine}";
            File.AppendAllText(logPath, entry);
        }
        catch
        {
            // 日志写入失败（如磁盘只读或权限受限）时静默忽略，严禁触发二次异常
        }
    }
}
