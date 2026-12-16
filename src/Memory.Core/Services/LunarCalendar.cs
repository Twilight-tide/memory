using System.Globalization;

namespace Memory.Core.Services;

/// <summary>
/// 农历与公历互转，基于 BCL 的 ChineseLunisolarCalendar（1901–2100）。
/// 闰月生日的处理：没有对应闰月的年份按平月过；「三十」遇到小月按廿九过。
/// </summary>
public static class LunarCalendar
{
    public const int MinYear = 1901;
    public const int MaxYear = 2100;

    private static readonly ChineseLunisolarCalendar Calendar = new();

    /// <summary>农历 → 公历。</summary>
    public static bool TryToGregorian(int lunarYear, int lunarMonth, int lunarDay, out DateOnly date)
    {
        date = default;

        if (lunarYear < MinYear || lunarYear > MaxYear
            || lunarMonth < 1 || lunarMonth > 12
            || lunarDay < 1 || lunarDay > 30)
        {
            return false;
        }

        try
        {
            // GetLeapMonth 返回闰月在年内的序号（无闰月为 0），闰月之后的平月序号要 +1
            var leap = Calendar.GetLeapMonth(lunarYear);
            var monthIndex = leap != 0 && lunarMonth >= leap ? lunarMonth + 1 : lunarMonth;

            var days = Calendar.GetDaysInMonth(lunarYear, monthIndex);
            var day = Math.Min(lunarDay, days);

            date = DateOnly.FromDateTime(Calendar.ToDateTime(lunarYear, monthIndex, day, 0, 0, 0, 0, ChineseLunisolarCalendar.ChineseEra));
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>公历 → 农历。闰月归到同名平月（只用于显示/取年份）。</summary>
    public static (int Year, int Month, int Day, bool IsLeapMonth) FromGregorian(DateOnly date)
    {
        var time = date.ToDateTime(TimeOnly.MinValue);
        var year = Calendar.GetYear(time);
        var monthIndex = Calendar.GetMonth(time);
        var leap = Calendar.GetLeapMonth(year);

        var isLeap = leap != 0 && monthIndex == leap;
        var regularMonth = leap != 0 && monthIndex >= leap ? monthIndex - 1 : monthIndex;

        return (year, regularMonth, Calendar.GetDayOfMonth(time), isLeap);
    }
}
