namespace Memory.App.ViewModels;

/// <summary>全部记录列表里的一行：按下次发生日期展示，含已过去的一次性事件。</summary>
public sealed class RecordEntry
{
    public RecordEntry(string title, string category, DateOnly date, int days, bool pinned, string ordinalText)
    {
        Title = title;
        Category = category;
        Date = date;
        Days = days;
        Pinned = pinned;
        OrdinalText = ordinalText;
    }

    public string Title { get; }

    public string Category { get; }

    public DateOnly Date { get; }

    public int Days { get; }

    public bool Pinned { get; }

    public string OrdinalText { get; }

    public string DisplayTitle => Pinned ? $"★ {Title}" : Title;

    public string DateText => $"{Date.Month}/{Date.Day}";

    public string WhenText => Days switch
    {
        0 => "今天",
        > 0 => $"还有 {Days} 天",
        _ => $"已过去 {-Days} 天",
    };
}
