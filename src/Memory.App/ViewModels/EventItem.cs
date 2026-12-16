using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App.ViewModels;

/// <summary>日期格子里的一条纪念日。</summary>
public sealed class EventItem
{
    public EventItem(Anniversary source, DateOnly occurrence)
    {
        Source = source;
        Title = source.Title;
        Category = source.Category;

        var ordinal = AnniversaryCalculator.Ordinal(source, occurrence);
        OrdinalText = ordinal switch
        {
            null or <= 0 => string.Empty,
            var n => source.Category == "生日" ? $"{n} 岁" : $"第 {n} 年",
        };
    }

    public Anniversary Source { get; }

    public string Title { get; }

    public string Category { get; }

    public string OrdinalText { get; }

    public bool IsLunar => Source.IsLunar;

    public string CategoryText => IsLunar ? $"{Category} · 农历" : Category;

    public string Note => Source.Note;

    public bool HasNote => !string.IsNullOrWhiteSpace(Source.Note);
}
