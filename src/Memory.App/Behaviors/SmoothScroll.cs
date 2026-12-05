using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Memory.App.Behaviors;

/// <summary>
/// 滚轮平滑滚动。
/// 不做"每滚一格播放一段动画"——那样连续滚动时每格都会打断上一段缓动，手感发黏。
/// 这里改成"目标位置 + 每帧追随"：滚轮只推目标，渲染循环每帧靠近一点，输入永远不会被丢弃。
/// </summary>
public static class SmoothScroll
{
    /// <summary>每格滚轮推进多少"行"。按行高换算，保证按日/按周两种粒度的视觉速度一致。</summary>
    public static double RowsPerNotch { get; set; } = 1.0;

    // 拿不到行高时的兜底值
    private const double FallbackStep = 130;

    // 每帧吃掉剩余距离的比例由时间推导，见 Tau

    // 剩余不足这个像素数就直接对齐，避免指数收敛留下一条看不见的尾巴。
    private const double StopThreshold = 2.0;

    private sealed class State
    {
        public double Target;
    }

    private static readonly ConditionalWeakTable<ScrollViewer, State> States = new();
    private static readonly List<ScrollViewer> Active = [];
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static bool _hooked;
    private static double _lastTickMs;

    // 每帧最多推进一次。滚动本身会让 WPF 立刻再排一帧，
    // 不设上限会变成"越滚越快"的自激循环（实测能跑到 890fps，把 UI 线程占满）。
    // 120Hz 屏幕上按 60Hz 推进，每帧预算翻倍，实测掉帧更少。
    private const double MinFrameMs = 8.34;

    /// <summary>滑行时间常数（秒），越小越快。按时间而不是按帧算，与刷新率无关。</summary>
    public static double EasingSeconds { get; set; } = 0.25;

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(SmoothScroll),
        new PropertyMetadata(false, OnIsEnabledChanged));

    /// <summary>步长倍率。默认 1 行，按周视图用 0.6 让它一次移得更短。</summary>
    public static readonly DependencyProperty StepScaleProperty = DependencyProperty.RegisterAttached(
        "StepScale",
        typeof(double),
        typeof(SmoothScroll),
        new PropertyMetadata(1.0));

    public static void SetStepScale(DependencyObject element, double value) => element.SetValue(StepScaleProperty, value);

    public static double GetStepScale(DependencyObject element) => (double)element.GetValue(StepScaleProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    /// <summary>程序化滚动前调用，把动画目标对齐到当前真实位置并停止追随。</summary>
    public static void Release(DependencyObject root)
    {
        var viewer = FindScrollViewer(root);
        if (viewer is not null)
        {
            ReleaseViewer(viewer);
        }
    }

    private static void ReleaseViewer(ScrollViewer viewer)
    {
        States.GetOrCreateValue(viewer).Target = viewer.VerticalOffset;
        Active.Remove(viewer);
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        if (e.NewValue is true)
        {
            element.PreviewMouseWheel += OnPreviewMouseWheel;
            element.PreviewKeyDown += OnPreviewKeyDown;
            element.Loaded += OnElementLoaded;

            if (element.IsLoaded)
            {
                HookScrollBar(element);
            }
        }
        else
        {
            element.PreviewMouseWheel -= OnPreviewMouseWheel;
            element.PreviewKeyDown -= OnPreviewKeyDown;
            element.Loaded -= OnElementLoaded;
        }
    }

    private static void OnElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            HookScrollBar(element);
        }
    }

    /// <summary>
    /// 拖动滑块、点击轨道之前先放弃动画目标，否则动画会把视图拽回旧位置。
    /// 不能用"位置和上一帧不一致"来判断：ScrollToVerticalOffset 之后
    /// VerticalOffset 要等布局跑完才更新，那样会把动画自己误判成外部操作。
    /// </summary>
    private static void HookScrollBar(FrameworkElement element)
    {
        var viewer = FindScrollViewer(element);
        if (viewer is null)
        {
            return;
        }

        viewer.ApplyTemplate();

        if (viewer.Template?.FindName("PART_VerticalScrollBar", viewer) is not ScrollBar bar)
        {
            return;
        }

        bar.PreviewMouseLeftButtonDown -= OnScrollBarPressed;
        bar.PreviewMouseLeftButtonDown += OnScrollBarPressed;
        bar.RemoveHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted));
        bar.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted), true);
    }

    private static void OnScrollBarPressed(object sender, MouseButtonEventArgs e)
    {
        if (sender is ScrollBar { TemplatedParent: ScrollViewer viewer })
        {
            ReleaseViewer(viewer);
        }
    }

    private static void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is ScrollBar { TemplatedParent: ScrollViewer viewer })
        {
            ReleaseViewer(viewer);
        }
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var scrollKey = e.Key is Key.PageUp or Key.PageDown or Key.Home or Key.End;

        if (scrollKey && sender is DependencyObject root)
        {
            Release(root);
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not DependencyObject root)
        {
            return;
        }

        var viewer = FindScrollViewer(root);
        if (viewer is null || viewer.ScrollableHeight <= 0)
        {
            return;
        }

        var state = States.GetOrCreateValue(viewer);

        // 静止状态下先对齐真实位置；滚动中则在上一次目标上累加，输入不会被吞掉
        if (!Active.Contains(viewer))
        {
            state.Target = viewer.VerticalOffset;
        }

        var step = ResolveStep(viewer) * GetStepScale(root);

        state.Target = Math.Clamp(
            state.Target - e.Delta / 120.0 * step,
            0,
            viewer.ScrollableHeight);

        if (!Active.Contains(viewer))
        {
            Active.Add(viewer);
        }

        StartLoop();
        e.Handled = true;
    }

    private static void StartLoop()
    {
        if (_hooked)
        {
            return;
        }

        _hooked = true;
        CompositionTarget.Rendering += OnRendering;
    }

    private static void OnRendering(object? sender, EventArgs e)
    {
        var now = Clock.Elapsed.TotalMilliseconds;
        var deltaMs = now - _lastTickMs;

        if (deltaMs < MinFrameMs)
        {
            return;
        }

        _lastTickMs = now;

        var delta = Math.Min(0.05, deltaMs / 1000.0);
        var factor = 1 - Math.Exp(-delta / Math.Max(0.02, EasingSeconds));

        for (var i = Active.Count - 1; i >= 0; i--)
        {
            var viewer = Active[i];
            var state = States.GetOrCreateValue(viewer);
            var diff = state.Target - viewer.VerticalOffset;

            if (Math.Abs(diff) < StopThreshold)
            {
                if (Math.Abs(diff) > 0.05)
                {
                    viewer.ScrollToVerticalOffset(state.Target);
                }

                Active.RemoveAt(i);
                continue;
            }

            viewer.ScrollToVerticalOffset(viewer.VerticalOffset + diff * factor);
        }

        if (Active.Count == 0)
        {
            CompositionTarget.Rendering -= OnRendering;
            _hooked = false;
        }
    }

    /// <summary>
    /// 一格滚轮的位移 = 当前行高 × RowsPerNotch。
    /// 按日一行 74px、按周一行约 150px，如果固定 130px，按日会翻过近两行、按周不到一行。
    /// </summary>
    private static double ResolveStep(ScrollViewer viewer)
    {
        var item = FindFirstItem(viewer);
        var height = item?.ActualHeight ?? 0;

        if (height < 40)
        {
            return FallbackStep;
        }

        return Math.Clamp(height * RowsPerNotch, 48, 400);
    }

    private static ListBoxItem? FindFirstItem(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is ListBoxItem item)
            {
                return item;
            }

            var nested = FindFirstItem(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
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
