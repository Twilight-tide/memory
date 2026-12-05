using System.Windows.Threading;
using Memory.App.ViewModels;
using Memory.Core.Abstractions;
using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App.Services;

/// <summary>提醒小窗里的一条记录。</summary>
public sealed class ReminderItem
{
    public ReminderItem(Anniversary source, DateOnly today, int daysBefore)
    {
        DaysBefore = daysBefore;
        Title = source.Title;

        var occurrence = today.AddDays(daysBefore);
        var ordinal = new EventItem(source, occurrence).OrdinalText;

        Detail = string.IsNullOrEmpty(ordinal) ? source.Category : $"{source.Category} · {ordinal}";
        When = daysBefore == 0 ? "今天" : $"还有 {daysBefore} 天";
    }

    public string Title { get; }

    public string Detail { get; }

    public string When { get; }

    public int DaysBefore { get; }
}

/// <summary>
/// 每天检查一次到期的纪念日。到点后同一天只弹一次，状态落在 reminder-state.json。
/// 用轮询而不是定时到点触发：电脑休眠、改系统时间、跨天都能自然恢复。
/// </summary>
public sealed class ReminderService : IDisposable
{
    private readonly IAnniversaryRepository _repository;
    private readonly ReminderStateStore _stateStore;
    private readonly AppSettings _settings;
    private readonly Action<IReadOnlyList<ReminderItem>> _present;
    private readonly ReminderState _state;
    private readonly DispatcherTimer _timer;

    public ReminderService(
        IAnniversaryRepository repository,
        ReminderStateStore stateStore,
        AppSettings settings,
        Action<IReadOnlyList<ReminderItem>> present)
    {
        _repository = repository;
        _stateStore = stateStore;
        _settings = settings;
        _present = present;
        _state = stateStore.Load();

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(30),
        };

        _timer.Tick += (_, _) => Check();
    }

    public void Start()
    {
        _timer.Start();
        Check();
    }

    /// <summary>检查一次；返回 true 表示这次真的弹了提醒。</summary>
    public bool Check()
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        if (_state.LastNotifiedDate == today || now.Hour < _settings.ReminderHour)
        {
            return false;
        }

        var due = new List<ReminderItem>();

        foreach (var item in _repository.GetAll())
        {
            if (!AnniversaryCalculator.ShouldRemind(item, today, out var daysBefore))
            {
                continue;
            }

            due.Add(new ReminderItem(item, today, daysBefore));
        }

        if (due.Count == 0)
        {
            return false;
        }

        // 先落盘再弹窗：即使弹窗后崩溃，同一天也不会重复提醒
        _state.LastNotifiedDate = today;
        _stateStore.Save(_state);

        due.Sort((a, b) => a.DaysBefore.CompareTo(b.DaysBefore));
        _present(due);

        return true;
    }

    public void Dispose() => _timer.Stop();
}
