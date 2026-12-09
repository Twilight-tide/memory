using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memory.App.ViewModels;

namespace Memory.App.Views;

public partial class MonthCalendarView : UserControl
{
    public MonthCalendarView()
    {
        InitializeComponent();
    }

    /// <summary>点格子时触发，带出那一天的日期。</summary>
    public event EventHandler<DateOnly>? DayActivated;

    /// <summary>请求切到上/下个月（-1 / +1）。</summary>
    public event EventHandler<int>? MonthShiftRequested;

    private void OnPrevMonth(object sender, RoutedEventArgs e) => MonthShiftRequested?.Invoke(this, -1);

    private void OnNextMonth(object sender, RoutedEventArgs e) => MonthShiftRequested?.Invoke(this, 1);

    private void OnCellClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: MonthCell { Date: { } date } })
        {
            DayActivated?.Invoke(this, date);
        }
    }
}
