using System.IO;
using Microsoft.Data.Sqlite;

namespace Memory.App.Services;

/// <summary>
/// 每天启动时留一份数据库快照，只保留最近几份。
/// 只认 backup 目录下 memory-yyyyMMdd.db 这个命名，不会碰到别的文件。
/// </summary>
public static class BackupService
{
    public static void Run(string databasePath, int keep = 7)
    {
        try
        {
            var folder = Path.Combine(Path.GetDirectoryName(databasePath)!, "backup");
            Directory.CreateDirectory(folder);

            var target = Path.Combine(folder, $"memory-{DateTime.Now:yyyyMMdd}.db");

            using (var source = new SqliteConnection($"Data Source={databasePath}"))
            using (var destination = new SqliteConnection($"Data Source={target}"))
            {
                source.Open();
                destination.Open();
                source.BackupDatabase(destination);

                // 备份文件改成单文件日志模式：否则会留下 -wal/-shm，
                // 备份就变成"三个文件才算完整"，复制时很容易漏
                using var pragma = destination.CreateCommand();
                pragma.CommandText = "PRAGMA journal_mode=DELETE;";
                pragma.ExecuteNonQuery();
            }

            // 清掉旧版本遗留的伴生文件
            foreach (var sidecar in Directory.GetFiles(folder, "memory-*.db-*"))
            {
                File.Delete(sidecar);
            }

            var stale = Directory.GetFiles(folder, "memory-*.db")
                .OrderByDescending(file => Path.GetFileName(file), StringComparer.Ordinal)
                .Skip(keep);

            foreach (var file in stale)
            {
                File.Delete(file);
            }
        }
        catch
        {
            // 备份失败不能挡住启动
        }
    }
}
