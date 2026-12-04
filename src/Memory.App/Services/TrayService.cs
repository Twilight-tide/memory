using System.Windows;
using Forms = System.Windows.Forms;

namespace Memory.App.Services;

/// <summary>系统托盘：关闭窗口后程序常驻，双击或右键菜单可唤回。</summary>
public sealed class TrayService : IDisposable
{
    private readonly MainWindow _window;
    private readonly Forms.NotifyIcon _icon;

    public TrayService(MainWindow window)
    {
        _window = window;

        _icon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "记忆",
            Visible = true,
            ContextMenuStrip = BuildMenu(),
        };

        _icon.DoubleClick += (_, _) => ShowWindow();
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();

        var open = new Forms.ToolStripMenuItem("打开主窗口");
        open.Click += (_, _) => ShowWindow();

        var exit = new Forms.ToolStripMenuItem("退出");
        exit.Click += (_, _) => ExitApp();

        menu.Items.Add(open);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exit);

        return menu;
    }

    private void ShowWindow()
    {
        _window.Show();

        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    private void ExitApp()
    {
        _window.AllowClose();
        Application.Current.Shutdown();
    }

    public void NotifyHidden()
    {
        _icon.ShowBalloonTip(2500, "记忆", "程序已收进托盘，双击图标可以打开。", Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
