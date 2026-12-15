using Memory.Core.Models;

namespace Memory.Core.Services;

/// <summary>一条"接下来要发生"的记录。</summary>
public sealed record UpcomingOccurrence(Anniversary Item, DateOnly Date, int DaysUntil);

/// <summary>算出距离今天最近的若干条记录，用于首页提示与搜索结果。</summary>
public static class UpcomingCalculator
{
    public static IReadOnlyList<UpcomingOccurrence> Take(
        IEnumerable<Anniversary> items, DateOnly today, int count)
    {
        if (count <= 0)
        {
            return Array.Empty<UpcomingOccurrence>();
        }

        var list = new List<UpcomingOccurrence>();

        foreach (var item in items)
        {
            var date = AnniversaryCalculator.NextOccurrence(item, today);
            var days = date.DayNumber - today.DayNumber;

            // 已经过去的一次性事件不再出现在"接下来"里
            if (days >= 0)
            {
                list.Add(new UpcomingOccurrence(item, date, days));
            }
        }

        return list
            .OrderByDescending(x => x.Item.Pinned)
            .ThenBy(x => x.DaysUntil)
            .ThenBy(x => x.Item.Title, StringComparer.CurrentCulture)
            .Take(count)
            .ToList();
    }
}
