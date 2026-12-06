using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Memory.App.Behaviors;
using Memory.App.ViewModels;

namespace Memory.App.Views;

public partial class WeekCalendarView : UserControl
{
    public WeekCalendarView()
    {
        InitializeComponent();
    }

    /// <summary>点击某一天格子时触发（没有记录的日期也会触发）。</summary>
    public event EventHandler<DayRow>? ItemActivated;

    private void OnCellClick(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;

        while (node is not null)
        {
            if (node is FrameworkElement { DataContext: DayRow row })
            {
                ItemActivated?.Invoke(this, row);
                return;
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    public void ScrollToIndex(int index)
    {
        if (index < 0 || index >= Scroll.Items.Count)
        {
            return;
        }

        var item = Scroll.Items[index];
        SmoothScroll.Release(Scroll);
        Scroll.ScrollIntoView(item);
        AlignTop(item);
    }

    /// <summary>当前视口顶部那一周的起始日期，切换视图时用它做锚点。</summary>
    public DateOnly? TopDate()
    {
        var item = HitItem();

        return item?.DataContext is WeekRow week && week.Days.Count > 0
            ? week.Days[0].Date
            : null;
    }

    private ListBoxItem? HitItem()
    {
        var viewer = DayCalendarView.FindScrollViewer(this);
        if (viewer is null || viewer.ActualWidth <= 0)
        {
            return null;
        }

        var hit = viewer.InputHitTest(new Point(viewer.ActualWidth / 2, 80)) as DependencyObject;

        while (hit is not null && hit is not ListBoxItem)
        {
            hit = VisualTreeHelper.GetParent(hit);
        }

        return hit as ListBoxItem;
    }

    private void AlignTop(object item)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (Scroll.ItemContainerGenerator.ContainerFromItem(item) is not FrameworkElement container)
            {
                return;
            }

            var viewer = DayCalendarView.FindScrollViewer(this);
            if (viewer is null)
            {
                return;
            }

            var offset = container.TransformToAncestor(viewer).Transform(new Point(0, 0)).Y;
            if (Math.Abs(offset) < 0.5)
            {
                return;
            }

            SmoothScroll.Release(Scroll);
            viewer.ScrollToVerticalOffset(viewer.VerticalOffset + offset);
        }));
    }
}
