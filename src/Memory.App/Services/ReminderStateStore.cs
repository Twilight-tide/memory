using System.IO;
using System.Text.Json;

namespace Memory.App.Services;

/// <summary>提醒的运行时状态，和用户设置分开放，避免改设置时把它覆盖掉。</summary>
public sealed class ReminderState
{
    public DateOnly? LastNotifiedDate { get; set; }
}

public sealed class ReminderStateStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public ReminderStateStore(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Memory",
            "reminder-state.json");
    }

    public string FilePath { get; }

    public ReminderState Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<ReminderState>(File.ReadAllText(FilePath), Options) ?? new ReminderState()
                : new ReminderState();
        }
        catch
        {
            return new ReminderState();
        }
    }

    public void Save(ReminderState state)
    {
        try
        {
            var folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(FilePath, JsonSerializer.Serialize(state, Options));
        }
        catch
        {
            // 状态写不进去最多是重复提醒一次，不影响使用
        }
    }
}
