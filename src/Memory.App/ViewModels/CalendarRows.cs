namespace Memory.App.ViewModels;

/// <summary>日历里的一行日期。按日和按周共用同一个对象，避免重复分配。</summary>
public sealed class DayRow
{
    public DayRow(DateOnly date, DateOnly today, IReadOnlyList<EventItem> items)
    {
        Date = date;
        Items = items;
        IsToday = date == today;
    }

    public DateOnly Date { get; }

    public IReadOnlyList<EventItem> Items { get; }

    public bool IsToday { get; }

    public bool HasItems => Items.Count > 0;

    public string MonthLabel => $"{Date.Month}月";

    public string DayLabel => Date.Day.ToString();

    public string WeekLabel => WeekdayText.Of(Date);
}

/// <summary>按周视图里的一行，含 7 个日期（最后一周年份边界可能不足 7 天）。</summary>
public sealed class WeekRow
{
    public WeekRow(IReadOnlyList<DayRow> days)
    {
        Days = days;
        IsCurrentWeek = false;

        foreach (var day in days)
        {
            if (day.IsToday)
            {
                IsCurrentWeek = true;
                break;
            }
        }
    }

    public IReadOnlyList<DayRow> Days { get; }

    public bool IsCurrentWeek { get; }

    public string RangeLabel
    {
        get
        {
            var start = Days[0].Date;
            var end = Days[Days.Count - 1].Date;

            // 跨年周把年份带上，否则"12 月 29 日 — 1 月 4 日"看不出分属两年
            return start.Year == end.Year
                ? $"{start.Month} 月 {start.Day} 日 — {end.Month} 月 {end.Day} 日"
                : $"{start.Year} 年 {start.Month} 月 {start.Day} 日 — {end.Year} 年 {end.Month} 月 {end.Day} 日";
        }
    }
}

internal static class WeekdayText
{
    private static readonly string[] Names = ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];

    public static string Of(DateOnly date) => Names[(int)date.DayOfWeek];
}
