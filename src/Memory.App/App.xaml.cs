using System.Threading;
using System.Windows;
using Memory.App.Services;

namespace Memory.App;

public partial class App : Application
{
    private const string MutexName = @"Local\Memory.App.SingleInstance";

    private Mutex? _mutex;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show("记忆已经在运行了，请从系统托盘打开。", "记忆",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var window = new MainWindow();
        MainWindow = window;

        _tray = new TrayService(window);
        window.HiddenToTray += (_, _) => _tray?.NotifyHidden();

        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
