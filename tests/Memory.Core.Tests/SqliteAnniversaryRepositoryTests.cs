using Memory.Core.Models;
using Memory.Data;
using Microsoft.Data.Sqlite;

namespace Memory.Core.Tests;

public sealed class SqliteAnniversaryRepositoryTests : IDisposable
{
    private readonly string _path;
    private readonly SqliteAnniversaryRepository _repository;

    public SqliteAnniversaryRepositoryTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"memory-test-{Guid.NewGuid():N}.db");
        _repository = new SqliteAnniversaryRepository(new MemoryDatabase(_path));
    }

    [Fact]
    public void 新增后能原样读回()
    {
        var item = new Anniversary
        {
            Title = "妈妈",
            Category = "生日",
            Date = new DateOnly(1968, 5, 12),
            Yearly = true,
            Note = "喜欢百合",
        };

        _repository.Add(item);

        var loaded = _repository.Find(item.Id);

        Assert.NotNull(loaded);
        Assert.Equal("妈妈", loaded.Title);
        Assert.Equal("生日", loaded.Category);
        Assert.Equal(new DateOnly(1968, 5, 12), loaded.Date);
        Assert.True(loaded.Yearly);
        Assert.Equal("喜欢百合", loaded.Note);
    }

    [Fact]
    public void 更新后内容被覆盖()
    {
        var item = new Anniversary { Title = "旧标题", Date = new DateOnly(2000, 1, 1) };
        _repository.Add(item);

        item.Title = "新标题";
        item.Date = new DateOnly(2001, 2, 3);
        _repository.Update(item);

        var loaded = _repository.Find(item.Id);
        Assert.NotNull(loaded);
        Assert.Equal("新标题", loaded.Title);
        Assert.Equal(new DateOnly(2001, 2, 3), loaded.Date);
    }

    [Fact]
    public void 删除后查不到()
    {
        var item = new Anniversary { Title = "临时", Date = new DateOnly(2020, 7, 1) };
        _repository.Add(item);

        _repository.Remove(item.Id);

        Assert.Null(_repository.Find(item.Id));
        Assert.Empty(_repository.GetAll());
    }

    [Fact]
    public void 提醒天数往返不丢失()
    {
        var item = new Anniversary
        {
            Title = "结婚纪念",
            Date = new DateOnly(2015, 10, 1),
            Yearly = true,
            RemindDaysBefore = [0, 3, 7],
        };

        _repository.Add(item);

        var loaded = _repository.Find(item.Id);
        Assert.NotNull(loaded);
        Assert.Equal([0, 3, 7], loaded.RemindDaysBefore);
    }

    [Fact]
    public void 全部记录按日期排序()
    {
        _repository.Add(new Anniversary { Title = "较晚", Date = new DateOnly(2020, 12, 1) });
        _repository.Add(new Anniversary { Title = "较早", Date = new DateOnly(1990, 1, 1) });

        var all = _repository.GetAll();

        Assert.Equal(2, all.Count);
        Assert.Equal("较早", all[0].Title);
        Assert.Equal("较晚", all[1].Title);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        foreach (var file in new[] { _path, $"{_path}-wal", $"{_path}-shm" })
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}
