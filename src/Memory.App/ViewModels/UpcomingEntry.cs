using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App.ViewModels;

/// <summary>顶部"接下来"和搜索结果共用的一行显示数据。</summary>
public sealed class UpcomingEntry
{
    public UpcomingEntry(UpcomingOccurrence source)
        : this(source.Item.Title, source.Date, source.DaysUntil, source.Item.Pinned)
    {
    }

    public UpcomingEntry(string title, DateOnly date, int days, bool pinned = false)
    {
        Title = title;
        Date = date;
        Days = days;
        Pinned = pinned;
    }

    public bool Pinned { get; }

    public string DisplayTitle => Pinned ? $"★ {Title}" : Title;

    public string Title { get; }

    public DateOnly Date { get; }

    public int Days { get; }

    public string DateText => $"{Date.Month}/{Date.Day}";

    public string WhenText => Days switch
    {
        0 => "今天",
        > 0 => $"还有 {Days} 天",
        _ => $"已过去 {-Days} 天",
    };

    public string Tip => $"{Title} · {DateText} · {WhenText}";
}
