using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Memory.App.ViewModels;
using Memory.Core.Models;

namespace Memory.App;

public partial class MainWindow : Window
{
    private readonly CalendarViewModel _calendar;
    private bool _allowClose;

    public MainWindow()
    {
        InitializeComponent();

        // 标题栏带构建时间，方便确认当前跑的是哪一版
        var buildTime = File.GetLastWriteTime(typeof(MainWindow).Assembly.Location);
        Title = $"记忆  ·  构建 {buildTime:HH:mm:ss}";

        var today = DateOnly.FromDateTime(DateTime.Today);
        _calendar = new CalendarViewModel(Array.Empty<Anniversary>(), today);
        DataContext = _calendar;

        Loaded += (_, _) => MoveTo(_calendar.Today);
    }

    public event EventHandler? HiddenToTray;

    private void OnViewModeChanged(object sender, RoutedEventArgs e) => ApplyViewMode();

    private void OnGoToday(object sender, RoutedEventArgs e) => MoveTo(_calendar.Today);

    private void ApplyViewMode()
    {
        if (DayView is null || WeekView is null)
        {
            return;
        }

        var weekMode = WeekModeButton?.IsChecked == true;

        // 记住当前看到的是哪一天，切换粒度后回到同一段日期
        var anchor = weekMode ? DayView.TopDate() : WeekView.TopDate();

        DayView.Visibility = weekMode ? Visibility.Collapsed : Visibility.Visible;
        WeekView.Visibility = weekMode ? Visibility.Visible : Visibility.Collapsed;

        MoveTo(anchor ?? _calendar.Today);
    }

    private void MoveTo(DateOnly date)
    {
        var index = date.DayNumber - CalendarViewModel.RangeStart.DayNumber;

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            UpdateLayout();

            if (WeekModeButton?.IsChecked == true)
            {
                WeekView.ScrollToIndex(index / 7);
            }
            else
            {
                DayView.ScrollToIndex(index);
            }
        }));
    }

    /// <summary>允许真正关闭窗口（托盘菜单退出时调用）。</summary>
    public void AllowClose()
    {
        _allowClose = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            HiddenToTray?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.OnClosing(e);
    }
}
