namespace Memory.App.Services;

/// <summary>滚动条的对比度档位。</summary>
public enum ScrollContrast
{
    Light,
    Normal,
    Dark,
}

/// <summary>用户可调的外观与滚动手感。数值在 <see cref="Clamp"/> 里收进合理区间。</summary>
public sealed class AppSettings
{
    public double ScrollBarWidth { get; set; } = 14;

    public double ScrollThumbMinHeight { get; set; } = 48;

    public ScrollContrast ScrollBarContrast { get; set; } = ScrollContrast.Normal;

    /// <summary>一格滚轮滚过多少行。</summary>
    public double RowsPerNotch { get; set; } = 1.0;

    /// <summary>滑行时间常数（秒），越大越绵。</summary>
    public double EasingSeconds { get; set; } = 0.25;

    /// <summary>登录 Windows 时自动启动（静默进托盘），默认关闭。</summary>
    public bool AutoStart { get; set; }

    /// <summary>每天几点检查提醒（0-23），默认 9 点。</summary>
    public int ReminderHour { get; set; } = 9;

    public static AppSettings CreateDefault() => new();

    public void CopyFrom(AppSettings other)
    {
        ScrollBarWidth = other.ScrollBarWidth;
        ScrollThumbMinHeight = other.ScrollThumbMinHeight;
        ScrollBarContrast = other.ScrollBarContrast;
        RowsPerNotch = other.RowsPerNotch;
        EasingSeconds = other.EasingSeconds;
        AutoStart = other.AutoStart;
        ReminderHour = other.ReminderHour;
    }

    public void Clamp()
    {
        ScrollBarWidth = Math.Clamp(ScrollBarWidth, 8, 20);
        ScrollThumbMinHeight = Math.Clamp(ScrollThumbMinHeight, 24, 96);
        RowsPerNotch = Math.Clamp(RowsPerNotch, 0.4, 2.4);
        EasingSeconds = Math.Clamp(EasingSeconds, 0.08, 0.8);
        ReminderHour = Math.Clamp(ReminderHour, 0, 23);

        if (!Enum.IsDefined(ScrollBarContrast))
        {
            ScrollBarContrast = ScrollContrast.Normal;
        }
    }
}
