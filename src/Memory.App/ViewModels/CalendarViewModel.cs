using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App.ViewModels;

/// <summary>
/// 日历视图模型：铺满 1900-01-01 到 2100-12-31，同时按"天"和"周"两种粒度切好。
/// 数据量约 7.3 万天，但界面只渲染屏幕内十几行，靠的是 WPF 的虚拟化。
/// </summary>
public sealed class CalendarViewModel
{
    public static readonly DateOnly RangeStart = new(1900, 1, 1);
    public static readonly DateOnly RangeEnd = new(2100, 12, 31);

    public CalendarViewModel(IReadOnlyList<Anniversary>? items, DateOnly today, string? category = null)
    {
        Today = today;

        var total = RangeEnd.DayNumber - RangeStart.DayNumber + 1;
        TodayIndex = Math.Clamp(today.DayNumber - RangeStart.DayNumber, 0, total - 1);

        var source = items ?? Array.Empty<Anniversary>();
        if (!string.IsNullOrEmpty(category))
        {
            source = source.Where(item => item.Category == category).ToList();
        }

        var map = BuildOccurrences(source, RangeStart, RangeEnd);

        var days = new List<DayRow>(total);
        for (var i = 0; i < total; i++)
        {
            var date = RangeStart.AddDays(i);
            days.Add(new DayRow(date, today, Lookup(map, date)));
        }
        Days = days;

        var weeks = new List<WeekRow>(total / 7 + 1);
        foreach (var chunk in days.Chunk(7))
        {
            weeks.Add(new WeekRow(chunk));
        }
        Weeks = weeks;
    }

    public DateOnly Today { get; }

    /// <summary>今天在日期列表里的下标，用来把滚动条定位到今天。</summary>
    public int TodayIndex { get; }

    public int TodayWeekIndex => TodayIndex / 7;

    public IReadOnlyList<DayRow> Days { get; }

    public IReadOnlyList<WeekRow> Weeks { get; }

    private static IReadOnlyList<EventItem> Lookup(Dictionary<DateOnly, List<EventItem>> map, DateOnly date)
        => map.TryGetValue(date, out var list) ? list : Array.Empty<EventItem>();

    private static Dictionary<DateOnly, List<EventItem>> BuildOccurrences(
        IReadOnlyList<Anniversary> items, DateOnly start, DateOnly end)
    {
        var map = new Dictionary<DateOnly, List<EventItem>>();

        foreach (var item in items)
        {
            if (!item.Yearly)
            {
                if (item.Date >= start && item.Date <= end)
                {
                    Add(map, item.Date, new EventItem(item, item.Date));
                }
                continue;
            }

            // 循环纪念日不早于它自己的起始年份，否则 1990 年出生的人会在 1900 年就"过生日"
            var first = item.Date > start ? item.Date : start;
            var occurrence = AnniversaryCalculator.NextOccurrence(item, first);

            while (occurrence <= end)
            {
                Add(map, occurrence, new EventItem(item, occurrence));
                occurrence = AnniversaryCalculator.SafeDate(occurrence.Year + 1, item.Date.Month, item.Date.Day);
            }
        }

        return map;
    }

    private static void Add(Dictionary<DateOnly, List<EventItem>> map, DateOnly date, EventItem item)
    {
        if (!map.TryGetValue(date, out var list))
        {
            list = [];
            map[date] = list;
        }

        list.Add(item);
    }
}
