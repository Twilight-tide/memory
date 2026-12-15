using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.Core.Tests;

public class UpcomingCalculatorTests
{
    private static Anniversary Item(string title, int year, int month, int day, bool yearly = true)
        => new()
        {
            Title = title,
            Date = new DateOnly(year, month, day),
            Yearly = yearly,
        };

    [Fact]
    public void 按剩余天数升序排列()
    {
        var today = new DateOnly(2026, 12, 9);
        var items = new[]
        {
            Item("二十天后", 1990, 12, 29),
            Item("今天", 1990, 12, 9),
            Item("三天后", 1990, 12, 12),
        };

        var result = UpcomingCalculator.Take(items, today, 3);

        Assert.Equal(["今天", "三天后", "二十天后"], result.Select(x => x.Item.Title));
        Assert.Equal([0, 3, 20], result.Select(x => x.DaysUntil));
    }

    [Fact]
    public void 已过去的一次性事件不进入接下来()
    {
        var today = new DateOnly(2026, 12, 9);
        var items = new[]
        {
            Item("已经结束", 2024, 6, 30, yearly: false),
            Item("明年再说", 1990, 3, 1),
        };

        var result = UpcomingCalculator.Take(items, today, 3);

        Assert.Single(result);
        Assert.Equal("明年再说", result[0].Item.Title);
    }

    [Fact]
    public void 只取指定条数()
    {
        var today = new DateOnly(2026, 12, 9);
        var items = Enumerable.Range(1, 10)
            .Select(i => Item($"第{i}天", 1990, 12, i + 9))
            .ToList();

        var result = UpcomingCalculator.Take(items, today, 3);

        Assert.Equal(3, result.Count);
        Assert.Equal(1, result[0].DaysUntil);
    }

    [Fact]
    public void 置顶的记录排在最前()
    {
        var today = new DateOnly(2026, 12, 9);
        var pinned = Item("置顶的人", 1990, 3, 1);
        pinned.Pinned = true;

        var result = UpcomingCalculator.Take([Item("三天后", 1990, 12, 12), pinned], today, 3);

        Assert.Equal("置顶的人", result[0].Item.Title);
        Assert.Equal("三天后", result[1].Item.Title);
    }
}
