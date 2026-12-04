using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.Core.Tests;

public class AnniversaryCalculatorTests
{
    private static Anniversary Yearly(int year, int month, int day, params int[] remindDays)
        => new()
        {
            Title = "测试",
            Date = new DateOnly(year, month, day),
            Yearly = true,
            RemindDaysBefore = remindDays.Length > 0 ? remindDays : [0],
        };

    [Fact]
    public void 当天就是纪念日时返回零天()
    {
        var item = Yearly(1990, 12, 4);
        var today = new DateOnly(2026, 12, 4);

        Assert.Equal(0, AnniversaryCalculator.DaysUntil(item, today));
        Assert.Equal(new DateOnly(2026, 12, 4), AnniversaryCalculator.NextOccurrence(item, today));
    }

    [Fact]
    public void 今年的日子已过时顺延到明年()
    {
        var item = Yearly(1990, 12, 3);
        var today = new DateOnly(2026, 12, 4);

        Assert.Equal(new DateOnly(2027, 12, 3), AnniversaryCalculator.NextOccurrence(item, today));
    }

    [Fact]
    public void 闰日在平年顺延到三月一日()
    {
        var item = Yearly(2000, 2, 29);
        var today = new DateOnly(2027, 1, 1);

        Assert.Equal(new DateOnly(2027, 3, 1), AnniversaryCalculator.NextOccurrence(item, today));
    }

    [Fact]
    public void 闰日在闰年仍是二月二十九日()
    {
        var item = Yearly(2000, 2, 29);
        var today = new DateOnly(2028, 1, 1);

        Assert.Equal(new DateOnly(2028, 2, 29), AnniversaryCalculator.NextOccurrence(item, today));
    }

    [Fact]
    public void 一次性事件不推年份且已过去返回负数()
    {
        var item = new Anniversary
        {
            Title = "毕业",
            Date = new DateOnly(2023, 6, 30),
            Yearly = false,
        };
        var today = new DateOnly(2026, 12, 4);

        Assert.Equal(new DateOnly(2023, 6, 30), AnniversaryCalculator.NextOccurrence(item, today));
        Assert.True(AnniversaryCalculator.DaysUntil(item, today) < 0);
    }

    [Fact]
    public void 周年数按发生年份减起始年份()
    {
        var item = Yearly(1968, 5, 12);
        var occurrence = new DateOnly(2026, 5, 12);

        Assert.Equal(58, AnniversaryCalculator.Ordinal(item, occurrence));
    }

    [Fact]
    public void 不记得年份时不计算周年数()
    {
        var item = new Anniversary
        {
            Title = "老同学",
            Date = new DateOnly(2000, 5, 12),
            Yearly = true,
            HasYear = false,
        };

        Assert.Null(AnniversaryCalculator.Ordinal(item, new DateOnly(2026, 5, 12)));
    }

    [Fact]
    public void 提醒只在设定的提前天数命中()
    {
        var item = Yearly(1990, 12, 7, 0, 3);
        var today = new DateOnly(2026, 12, 4);

        Assert.True(AnniversaryCalculator.ShouldRemind(item, today, out var daysBefore));
        Assert.Equal(3, daysBefore);
    }

    [Fact]
    public void 已过去的一次性事件不会触发提醒()
    {
        var item = new Anniversary
        {
            Title = "毕业",
            Date = new DateOnly(2023, 6, 30),
            Yearly = false,
            RemindDaysBefore = [0],
        };

        Assert.False(AnniversaryCalculator.ShouldRemind(item, new DateOnly(2026, 12, 4), out _));
    }
}
