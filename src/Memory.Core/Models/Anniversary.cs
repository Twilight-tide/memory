namespace Memory.Core.Models;

/// <summary>
/// 一条纪念日记录。日期始终保存完整年月日；
/// 记不清年份时把 <see cref="HasYear"/> 置为 false，此时不计算周年数。
/// </summary>
public sealed class Anniversary
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    /// <summary>生日 / 纪念日 / 节日 / 其他</summary>
    public string Category { get; set; } = "纪念日";

    public DateOnly Date { get; set; }

    /// <summary>true 表示每年循环（生日、结婚纪念日）；false 表示只发生一次。</summary>
    public bool Yearly { get; set; } = true;

    /// <summary>是否记得起始年份。为 false 时 <see cref="Date"/> 的年份只是占位值。</summary>
    public bool HasYear { get; set; } = true;

    /// <summary>是否为农历。为 true 时月、日看 <see cref="LunarMonth"/>/<see cref="LunarDay"/>，Date 只取年份。</summary>
    public bool IsLunar { get; set; }

    /// <summary>农历月（1–12），仅 IsLunar 时有效。</summary>
    public int LunarMonth { get; set; }

    /// <summary>农历日（1–30），仅 IsLunar 时有效。</summary>
    public int LunarDay { get; set; }

    /// <summary>提前几天提醒，0 表示当天。例如 [0, 1, 7]。</summary>
    public int[] RemindDaysBefore { get; set; } = [0];

    public string Note { get; set; } = string.Empty;

    public bool Pinned { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.Now;
}
