using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Memory.App.Behaviors;
using Memory.App.ViewModels;

namespace Memory.App.Views;

public partial class DayCalendarView : UserControl
{
    public DayCalendarView()
    {
        InitializeComponent();
    }

    /// <summary>点击某一天的卡片时触发。空日期也会触发，用于"点空白处新建"。</summary>
    public event EventHandler<DayRow>? ItemActivated;

    private void OnListClick(object sender, MouseButtonEventArgs e)
    {
        var item = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);

        if (item?.DataContext is DayRow row)
        {
            ItemActivated?.Invoke(this, row);
        }
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
            {
                return match;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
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

    /// <summary>当前视口顶部那一行的日期，切换视图时用它做锚点。</summary>
    public DateOnly? TopDate() => HitItem()?.DataContext is DayRow row ? row.Date : null;

    private ListBoxItem? HitItem()
    {
        var viewer = FindScrollViewer(this);
        if (viewer is null || viewer.ActualWidth <= 0)
        {
            return null;
        }

        var hit = viewer.InputHitTest(new Point(viewer.ActualWidth / 2, 10)) as DependencyObject;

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

            var viewer = FindScrollViewer(this);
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

    internal static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is ScrollViewer viewer)
            {
                return viewer;
            }

            var nested = FindScrollViewer(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
