using System.Globalization;
using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.Core.Tests;

public class LunarCalendarTests
{
    [Theory]
    [InlineData(2024, 2024, 2, 10)]
    [InlineData(2025, 2025, 1, 29)]
    [InlineData(2026, 2026, 2, 17)]
    public void 正月初一是春节(int lunarYear, int year, int month, int day)
    {
        Assert.True(LunarCalendar.TryToGregorian(lunarYear, 1, 1, out var date));
        Assert.Equal(new DateOnly(year, month, day), date);
    }

    [Fact]
    public void 闰月年份的平月不会错位()
    {
        // 2023 年有闰二月：二月初一 2/20，三月初一 4/20；3/22 是闰二月初一
        Assert.True(LunarCalendar.TryToGregorian(2023, 2, 1, out var second));
        Assert.Equal(new DateOnly(2023, 2, 20), second);

        Assert.True(LunarCalendar.TryToGregorian(2023, 3, 1, out var third));
        Assert.Equal(new DateOnly(2023, 4, 20), third);

        var (year, month, day, leap) = LunarCalendar.FromGregorian(new DateOnly(2023, 3, 22));
        Assert.True(leap);
        Assert.Equal((2023, 2, 1), (year, month, day));
    }

    [Fact]
    public void 三十遇到小月按廿九()
    {
        var calendar = new ChineseLunisolarCalendar();

        for (var year = 2020; year < 2040; year++)
        {
            var leap = calendar.GetLeapMonth(year);

            for (var monthIndex = 1; monthIndex <= 13; monthIndex++)
            {
                if (leap != 0 && monthIndex == leap)
                {
                    continue;
                }

                if (calendar.GetDaysInMonth(year, monthIndex) != 29)
                {
                    continue;
                }

                var regularMonth = leap != 0 && monthIndex > leap ? monthIndex - 1 : monthIndex;

                Assert.True(LunarCalendar.TryToGregorian(year, regularMonth, 30, out var clamped));
                Assert.True(LunarCalendar.TryToGregorian(year, regularMonth, 29, out var exact));
                Assert.Equal(exact, clamped);
                return;
            }
        }

        Assert.Fail("没找到只有 29 天的月份");
    }

    [Fact]
    public void 超出支持范围返回失败()
    {
        Assert.False(LunarCalendar.TryToGregorian(1900, 1, 1, out _));
        Assert.False(LunarCalendar.TryToGregorian(2101, 1, 1, out _));
        Assert.False(LunarCalendar.TryToGregorian(2026, 13, 1, out _));
        Assert.False(LunarCalendar.TryToGregorian(2026, 1, 31, out _));
    }
}

public class LunarAnniversaryTests
{
    private static Anniversary Lunar(int lunarYear, int month, int day) => new()
    {
        Title = "农历",
        Date = new DateOnly(lunarYear, 1, 1),
        Category = "生日",
        Yearly = true,
        HasYear = true,
        IsLunar = true,
        LunarMonth = month,
        LunarDay = day,
    };

    [Fact]
    public void 下一次是今年农历生日()
    {
        var item = Lunar(1990, 8, 15);
        var next = AnniversaryCalculator.NextOccurrence(item, new DateOnly(2026, 9, 1));

        var (year, month, day, _) = LunarCalendar.FromGregorian(next);
        Assert.Equal((2026, 8, 15), (year, month, day));
        Assert.True(next >= new DateOnly(2026, 9, 1));
    }

    [Fact]
    public void 过了之后就找明年()
    {
        var item = Lunar(1990, 8, 15);
        var thisYear = AnniversaryCalculator.NextOccurrence(item, new DateOnly(2026, 9, 1));
        var next = AnniversaryCalculator.NextOccurrence(item, thisYear.AddDays(1));

        Assert.True(next > thisYear);

        var (year, month, day, _) = LunarCalendar.FromGregorian(next);
        Assert.Equal((2027, 8, 15), (year, month, day));
    }

    [Fact]
    public void 农历周年按农历年算()
    {
        var item = Lunar(1990, 8, 15);
        var occurrence = AnniversaryCalculator.NextOccurrence(item, new DateOnly(2026, 9, 1));

        Assert.Equal(36, AnniversaryCalculator.Ordinal(item, occurrence));
    }

    [Fact]
    public void 腊月生日在公历次年按上一个农历年算()
    {
        var item = Lunar(1990, 12, 15);
        var occurrence = AnniversaryCalculator.NextOccurrence(item, new DateOnly(2026, 12, 20));
        var (lunarYear, _, _, _) = LunarCalendar.FromGregorian(occurrence);

        Assert.Equal(2026, lunarYear);
        Assert.Equal(lunarYear - 1990, AnniversaryCalculator.Ordinal(item, occurrence));
    }
}
