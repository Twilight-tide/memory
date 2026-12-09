using System.Threading;
using System.Windows;
using Memory.App.Services;
using Memory.Data;

namespace Memory.App;

public partial class App : Application
{
    private const string MutexName = @"Local\Memory.App.SingleInstance";

    private Mutex? _mutex;
    private TrayService? _tray;
    private ReminderService? _reminder;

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

        MemoryDatabase database;
        try
        {
            database = new MemoryDatabase();
        }
        catch (Exception error)
        {
            MessageBox.Show($"无法打开本地数据库：{error.Message}", "记忆",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        var repository = new SqliteAnniversaryRepository(database);

        // 每天留一份快照，最多保留 7 份
        BackupService.Run(database.FilePath);

        // 设置要在窗口创建之前应用，滚动条样式用的是 DynamicResource
        var settingsStore = new SettingsStore();
        var settings = settingsStore.Load();
        SettingsApplier.Apply(settings);

        // 以设置为准同步注册表：勾了但路径变了会改写，取消了会清掉
        AutoStartService.TryApply(settings.AutoStart, out _);

        var window = new MainWindow(repository, settingsStore, settings);
        MainWindow = window;

        _tray = new TrayService(window);
        window.HiddenToTray += (_, _) => _tray?.NotifyHidden();

        // 开机自启时不弹窗口，静默进托盘
        if (!e.Args.Contains(AutoStartService.AutoStartArgument))
        {
            window.Show();
        }

        _reminder = new ReminderService(repository, new ReminderStateStore(), settings, items =>
        {
            var toast = new Views.ReminderWindow(items, () =>
            {
                window.Show();

                if (window.WindowState == WindowState.Minimized)
                {
                    window.WindowState = WindowState.Normal;
                }

                window.Activate();
            });

            toast.Show();
        });

        _reminder.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _reminder?.Dispose();
        _tray?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
