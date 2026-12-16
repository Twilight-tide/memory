using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App.ViewModels;

/// <summary>
/// 单年日历视图模型：只铺一年（1 月 1 日到 12 月 31 日），同时按"天"和"周"两种粒度切好。
/// 按周视图从 1 月 1 日所在周的周一开始，到 12 月 31 日所在周的周日结束，
/// 因此首尾两周可能包含上一年 12 月或次年 1 月的日期。
/// </summary>
public sealed class CalendarViewModel
{
    public const int MinYear = 1900;
    public const int MaxYear = 2100;

    public CalendarViewModel(IReadOnlyList<Anniversary>? items, int year, DateOnly today, string? category = null)
    {
        Year = Math.Clamp(year, MinYear, MaxYear);
        Today = today;

        YearStart = new DateOnly(Year, 1, 1);
        YearEnd = new DateOnly(Year, 12, 31);

        // 周一为一周之首：(DayOfWeek + 6) % 7 得到与本周一的天数差；
        // 周日为周末：(7 - DayOfWeek) % 7，周日自身为 0
        WeekStart = YearStart.AddDays(-(((int)YearStart.DayOfWeek + 6) % 7));
        WeekEnd = YearEnd.AddDays((7 - (int)YearEnd.DayOfWeek) % 7);

        var source = items ?? Array.Empty<Anniversary>();
        if (!string.IsNullOrEmpty(category))
        {
            source = source.Where(item => item.Category == category).ToList();
        }

        // 跨年周里露出的邻年日期也要有内容，所以按周边界构建
        var map = BuildOccurrences(source, WeekStart, WeekEnd);

        var rows = new Dictionary<DateOnly, DayRow>(370);
        DayRow RowOf(DateOnly date)
        {
            if (!rows.TryGetValue(date, out var row))
            {
                row = new DayRow(date, today, Lookup(map, date));
                rows[date] = row;
            }

            return row;
        }

        var dayCount = YearEnd.DayNumber - YearStart.DayNumber + 1;
        var days = new List<DayRow>(dayCount);
        for (var i = 0; i < dayCount; i++)
        {
            days.Add(RowOf(YearStart.AddDays(i)));
        }

        Days = days;

        var weekCount = (WeekEnd.DayNumber - WeekStart.DayNumber + 1) / 7;
        var weeks = new List<WeekRow>(weekCount);
        for (var i = 0; i < weekCount; i++)
        {
            var start = WeekStart.AddDays(i * 7);
            var cells = new List<DayRow>(7);
            for (var d = 0; d < 7; d++)
            {
                cells.Add(RowOf(start.AddDays(d)));
            }

            weeks.Add(new WeekRow(cells));
        }

        Weeks = weeks;
    }

    public int Year { get; }

    public DateOnly Today { get; }

    public DateOnly YearStart { get; }

    public DateOnly YearEnd { get; }

    /// <summary>按周视图的第一天（1 月 1 日所在周的周一）。</summary>
    public DateOnly WeekStart { get; }

    /// <summary>按周视图的最后一天（12 月 31 日所在周的周日）。</summary>
    public DateOnly WeekEnd { get; }

    public IReadOnlyList<DayRow> Days { get; }

    public IReadOnlyList<WeekRow> Weeks { get; }

    /// <summary>日期在按日列表里的下标；不在本年时返回 -1。</summary>
    public int DayIndexOf(DateOnly date)
        => date.Year == Year ? date.DayNumber - YearStart.DayNumber : -1;

    /// <summary>日期所在周在按周列表里的下标；不在本年范围内时返回 -1。</summary>
    public int WeekIndexOf(DateOnly date)
    {
        var diff = date.DayNumber - WeekStart.DayNumber;

        if (diff < 0)
        {
            return -1;
        }

        var index = diff / 7;
        return index < Weeks.Count ? index : -1;
    }

    private static IReadOnlyList<EventItem> Lookup(Dictionary<DateOnly, List<EventItem>> map, DateOnly date)
        => map.TryGetValue(date, out var list) ? list : Array.Empty<EventItem>();

    private static Dictionary<DateOnly, List<EventItem>> BuildOccurrences(
        IReadOnlyList<Anniversary> items, DateOnly start, DateOnly end)
    {
        var map = new Dictionary<DateOnly, List<EventItem>>();

        foreach (var item in items)
        {
            if (item.IsLunar)
            {
                AddLunarOccurrences(map, item, start, end);
                continue;
            }

            if (!item.Yearly)
            {
                if (item.Date >= start && item.Date <= end)
                {
                    Add(map, item.Date, new EventItem(item, item.Date));
                }
                continue;
            }

            // 循环纪念日不早于它自己的起始年份，否则 1990 年出生的人会在 1900 年就"过生日"；
            // 不记得年份的记录没有起始年份，只按「月-日」循环，从范围起点开始算
            var first = item.HasYear && item.Date > start ? item.Date : start;
            var occurrence = AnniversaryCalculator.NextOccurrence(item, first);

            while (occurrence <= end)
            {
                Add(map, occurrence, new EventItem(item, occurrence));
                occurrence = AnniversaryCalculator.SafeDate(occurrence.Year + 1, item.Date.Month, item.Date.Day);
            }
        }

        return map;
    }

    private static void AddLunarOccurrences(
        Dictionary<DateOnly, List<EventItem>> map, Anniversary item, DateOnly start, DateOnly end)
    {
        if (!item.Yearly)
        {
            if (LunarCalendar.TryToGregorian(item.Date.Year, item.LunarMonth, item.LunarDay, out var once)
                && once >= start && once <= end)
            {
                Add(map, once, new EventItem(item, once));
            }

            return;
        }

        // 公历范围可能跨两个农历年：按农历年逐个换算，落在范围内的才收
        var firstLunarYear = LunarCalendar.FromGregorian(start).Year;
        var lastLunarYear = LunarCalendar.FromGregorian(end).Year;

        for (var lunarYear = firstLunarYear; lunarYear <= lastLunarYear; lunarYear++)
        {
            if (item.HasYear && lunarYear < item.Date.Year)
            {
                continue;
            }

            if (!LunarCalendar.TryToGregorian(lunarYear, item.LunarMonth, item.LunarDay, out var date))
            {
                continue;
            }

            if (date >= start && date <= end)
            {
                Add(map, date, new EventItem(item, date));
            }
        }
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
