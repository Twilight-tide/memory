using System.Windows;
using System.Windows.Media;
using Memory.App.Behaviors;

namespace Memory.App.Services;

/// <summary>
/// 把设置写进应用资源与滚动行为。
/// 滚动条样式用的是 DynamicResource，所以改完立即生效，不用重建窗口。
/// </summary>
public static class SettingsApplier
{
    public static void Apply(AppSettings settings)
    {
        settings.Clamp();

        var resources = Application.Current.Resources;

        resources["ScrollBarWidth"] = settings.ScrollBarWidth;
        resources["ScrollThumbMinHeight"] = settings.ScrollThumbMinHeight;

        var (track, thumb, hover) = Palette(settings.ScrollBarContrast);
        resources["ScrollTrackBrush"] = Frozen(track);
        resources["ScrollThumbBrush"] = Frozen(thumb);
        resources["ScrollThumbHoverBrush"] = Frozen(hover);

        SmoothScroll.RowsPerNotch = settings.RowsPerNotch;
        SmoothScroll.EasingSeconds = settings.EasingSeconds;
    }

    private static (Color Track, Color Thumb, Color Hover) Palette(ScrollContrast contrast) => contrast switch
    {
        ScrollContrast.Light => (
            Color.FromRgb(0xF6, 0xEF, 0xE6),
            Color.FromRgb(0xC9, 0xB5, 0x9C),
            Color.FromRgb(0xB0, 0x98, 0x7C)),

        ScrollContrast.Dark => (
            Color.FromRgb(0xE1, 0xD0, 0xBA),
            Color.FromRgb(0x85, 0x66, 0x46),
            Color.FromRgb(0x66, 0x49, 0x2F)),

        _ => (
            Color.FromRgb(0xEB, 0xDF, 0xCE),
            Color.FromRgb(0xA9, 0x8F, 0x71),
            Color.FromRgb(0x8C, 0x70, 0x52)),
    };

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
