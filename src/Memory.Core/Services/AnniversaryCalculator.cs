using Memory.Core.Models;

namespace Memory.Core.Services;

/// <summary>
/// 日期引擎。这个项目里最容易出错的地方，所有规则都由单元测试覆盖。
/// </summary>
public static class AnniversaryCalculator
{
    /// <summary>2 月 29 日出生的人，在平年按 3 月 1 日计算。</summary>
    public static DateOnly SafeDate(int year, int month, int day)
    {
        if (month == 2 && day == 29 && !DateTime.IsLeapYear(year))
        {
            return new DateOnly(year, 3, 1);
        }

        return new DateOnly(year, month, day);
    }

    /// <summary>
    /// 下一次发生的日期。一次性事件原样返回，即使已经过去。
    /// </summary>
    public static DateOnly NextOccurrence(Anniversary item, DateOnly today)
    {
        if (!item.Yearly)
        {
            return item.Date;
        }

        var candidate = SafeDate(today.Year, item.Date.Month, item.Date.Day);
        if (candidate < today)
        {
            candidate = SafeDate(today.Year + 1, item.Date.Month, item.Date.Day);
        }

        return candidate;
    }

    /// <summary>
    /// 距下一次还有几天。当天返回 0；已过去的一次性事件返回负数。
    /// </summary>
    public static int DaysUntil(Anniversary item, DateOnly today)
        => NextOccurrence(item, today).DayNumber - today.DayNumber;

    /// <summary>
    /// 第几周年 / 几岁。没有年份的一次性事件返回 null。
    /// </summary>
    public static int? Ordinal(Anniversary item, DateOnly occurrence)
    {
        if (!item.Yearly || !item.HasYear)
        {
            return null;
        }

        var value = occurrence.Year - item.Date.Year;
        return value >= 0 ? value : null;
    }

    /// <summary>
    /// 今天是否应该为这条记录弹提醒。已过去的一次性事件永远不会命中。
    /// </summary>
    public static bool ShouldRemind(Anniversary item, DateOnly today, out int daysBefore)
    {
        daysBefore = DaysUntil(item, today);
        return daysBefore >= 0 && item.RemindDaysBefore.Contains(daysBefore);
    }
}
