using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Memory.App.Services;

namespace Memory.App.Views;

/// <summary>右下角的提醒小窗：淡入、点击打开主窗口、12 秒后自动收起。</summary>
public partial class ReminderWindow : Window
{
    private readonly Action _openMain;
    private readonly DispatcherTimer _closeTimer;

    public ReminderWindow(IReadOnlyList<ReminderItem> items, Action openMain)
    {
        InitializeComponent();

        _openMain = openMain;
        ItemList.ItemsSource = items;

        _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            FadeOutAndClose();
        };

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;

        Left = area.Right - ActualWidth - 24;
        Top = area.Bottom - ActualHeight - 24;

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        _closeTimer.Start();
    }

    private void OnOpenMain(object sender, MouseButtonEventArgs e)
    {
        _closeTimer.Stop();
        _openMain();
        Close();
    }

    private void FadeOutAndClose()
    {
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }
}
