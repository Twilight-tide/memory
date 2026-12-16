using Microsoft.Data.Sqlite;

namespace Memory.Data;

/// <summary>SQLite 数据库：负责路径、连接与建表。</summary>
public sealed class MemoryDatabase
{
    public MemoryDatabase(string? filePath = null)
    {
        FilePath = filePath ?? DefaultPath();
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        Initialize();
    }

    public string FilePath { get; }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Memory",
        "memory.db");

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
        }.ToString());

        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA journal_mode=WAL;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    private void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS anniversaries (
                id          TEXT PRIMARY KEY,
                title       TEXT NOT NULL,
                category    TEXT NOT NULL,
                event_date  TEXT NOT NULL,
                yearly      INTEGER NOT NULL,
                has_year    INTEGER NOT NULL DEFAULT 1,
                is_lunar    INTEGER NOT NULL DEFAULT 0,
                lunar_month INTEGER NOT NULL DEFAULT 0,
                lunar_day   INTEGER NOT NULL DEFAULT 0,
                remind_days TEXT NOT NULL DEFAULT '0',
                note        TEXT NOT NULL DEFAULT '',
                pinned      INTEGER NOT NULL DEFAULT 0,
                created_at  TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_anniversaries_date ON anniversaries(event_date);
            """;

        command.ExecuteNonQuery();

        // 老库补列：农历月、日
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = connection.CreateCommand())
        {
            info.CommandText = "PRAGMA table_info(anniversaries);";
            using var reader = info.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }

        if (!columns.Contains("lunar_month"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE anniversaries ADD COLUMN lunar_month INTEGER NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }

        if (!columns.Contains("lunar_day"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE anniversaries ADD COLUMN lunar_day INTEGER NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }
    }
}
