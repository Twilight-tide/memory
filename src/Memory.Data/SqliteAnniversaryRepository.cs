using System.Globalization;
using Memory.Core.Abstractions;
using Memory.Core.Models;
using Microsoft.Data.Sqlite;

namespace Memory.Data;

/// <summary>纪念日仓储的 SQLite 实现。</summary>
public sealed class SqliteAnniversaryRepository : IAnniversaryRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string Columns = "id, title, category, event_date, yearly, has_year, is_lunar, lunar_month, lunar_day, remind_days, note, pinned, created_at";

    private readonly MemoryDatabase _database;

    public SqliteAnniversaryRepository(MemoryDatabase database) => _database = database;

    public IReadOnlyList<Anniversary> GetAll()
    {
        var result = new List<Anniversary>();

        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM anniversaries ORDER BY event_date";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(Read(reader));
        }

        return result;
    }

    public Anniversary? Find(Guid id)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM anniversaries WHERE id = $id";
        command.Parameters.AddWithValue("$id", id.ToString());

        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public void Add(Anniversary item)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO anniversaries (id, title, category, event_date, yearly, has_year, is_lunar, lunar_month, lunar_day, remind_days, note, pinned, created_at)
            VALUES ($id, $title, $category, $date, $yearly, $hasYear, $lunar, $lunarMonth, $lunarDay, $remind, $note, $pinned, $created)
            """;
        Bind(command, item);
        command.ExecuteNonQuery();
    }

    public void Update(Anniversary item)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE anniversaries SET
                title = $title,
                category = $category,
                event_date = $date,
                yearly = $yearly,
                has_year = $hasYear,
                is_lunar = $lunar,
                lunar_month = $lunarMonth,
                lunar_day = $lunarDay,
                remind_days = $remind,
                note = $note,
                pinned = $pinned
            WHERE id = $id
            """;
        Bind(command, item);
        command.ExecuteNonQuery();
    }

    public void Remove(Guid id)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM anniversaries WHERE id = $id";
        command.Parameters.AddWithValue("$id", id.ToString());
        command.ExecuteNonQuery();
    }

    private static void Bind(SqliteCommand command, Anniversary item)
    {
        command.Parameters.AddWithValue("$id", item.Id.ToString());
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$category", item.Category);
        command.Parameters.AddWithValue("$date", item.Date.ToString(DateFormat, CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$yearly", item.Yearly ? 1 : 0);
        command.Parameters.AddWithValue("$hasYear", item.HasYear ? 1 : 0);
        command.Parameters.AddWithValue("$lunar", item.IsLunar ? 1 : 0);
        command.Parameters.AddWithValue("$lunarMonth", item.LunarMonth);
        command.Parameters.AddWithValue("$lunarDay", item.LunarDay);
        command.Parameters.AddWithValue("$remind", string.Join(',', item.RemindDaysBefore));
        command.Parameters.AddWithValue("$note", item.Note);
        command.Parameters.AddWithValue("$pinned", item.Pinned ? 1 : 0);
        command.Parameters.AddWithValue("$created", item.CreatedAt.ToString("O", CultureInfo.InvariantCulture));
    }

    private static Anniversary Read(SqliteDataReader reader) => new()
    {
        Id = Guid.Parse(reader.GetString(0)),
        Title = reader.GetString(1),
        Category = reader.GetString(2),
        Date = DateOnly.ParseExact(reader.GetString(3), DateFormat, CultureInfo.InvariantCulture),
        Yearly = reader.GetInt32(4) != 0,
        HasYear = reader.GetInt32(5) != 0,
        IsLunar = reader.GetInt32(6) != 0,
        LunarMonth = reader.GetInt32(7),
        LunarDay = reader.GetInt32(8),
        RemindDaysBefore = ParseRemindDays(reader.GetString(9)),
        Note = reader.GetString(10),
        Pinned = reader.GetInt32(11) != 0,
        CreatedAt = DateTime.Parse(reader.GetString(12), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
    };

    private static int[] ParseRemindDays(string value)
    {
        var days = new List<int>();

        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out var day) && day >= 0)
            {
                days.Add(day);
            }
        }

        return days.Count > 0 ? [.. days] : [0];
    }
}
