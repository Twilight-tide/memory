namespace Memory.App.ViewModels;

/// <summary>月历里的一个格子。空白天用于补齐月初/月末的空位。</summary>
public sealed class MonthCell
{
    public MonthCell(DayRow? row, DateOnly? date, bool isToday)
    {
        Date = date;
        IsToday = isToday;
        Number = date?.Day.ToString() ?? string.Empty;

        if (row is not null)
        {
            // 格子窄，只放前两条，其余折成 +N
            Preview = row.Items.Count <= 2 ? row.Items : row.Items.Take(2).ToList();
            MoreText = row.Items.Count > 2 ? $"+{row.Items.Count - 2}" : string.Empty;
        }
        else
        {
            Preview = [];
            MoreText = string.Empty;
        }
    }

    public DateOnly? Date { get; }

    public bool IsToday { get; }

    public string Number { get; }

    public IReadOnlyList<EventItem> Preview { get; }

    public string MoreText { get; }

    public bool IsBlank => Date is null;

    public bool IsWeekend => Date is { } date && date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}

/// <summary>月历的一行（7 个格子）。</summary>
public sealed class MonthWeek
{
    public MonthWeek(IReadOnlyList<MonthCell> cells) => Cells = cells;

    public IReadOnlyList<MonthCell> Cells { get; }
}

/// <summary>某年某月的 7 列网格，周一开头，空白补齐。</summary>
public sealed class MonthGrid
{
    public MonthGrid(int year, int month, IReadOnlyList<DayRow> yearDays, DateOnly today)
    {
        Title = $"{year} 年 {month} 月";

        var byDate = yearDays.ToDictionary(day => day.Date);
        var first = new DateOnly(year, month, 1);
        var total = DateTime.DaysInMonth(year, month);
        var leading = ((int)first.DayOfWeek + 6) % 7;

        var cells = new List<MonthCell>();

        for (var i = 0; i < leading; i++)
        {
            cells.Add(new MonthCell(null, null, false));
        }

        for (var day = 1; day <= total; day++)
        {
            var date = new DateOnly(year, month, day);
            byDate.TryGetValue(date, out var row);
            cells.Add(new MonthCell(row, date, date == today));
        }

        while (cells.Count % 7 != 0)
        {
            cells.Add(new MonthCell(null, null, false));
        }

        var weeks = new List<MonthWeek>();
        for (var i = 0; i < cells.Count; i += 7)
        {
            weeks.Add(new MonthWeek(cells.Skip(i).Take(7).ToList()));
        }

        Weeks = weeks;
    }

    public string Title { get; }

    public IReadOnlyList<MonthWeek> Weeks { get; }
}
