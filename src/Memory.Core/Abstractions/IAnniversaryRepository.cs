using Memory.Core.Models;

namespace Memory.Core.Abstractions;

/// <summary>纪念日仓储。界面只依赖这个接口，不直接碰 SQLite。</summary>
public interface IAnniversaryRepository
{
    IReadOnlyList<Anniversary> GetAll();

    Anniversary? Find(Guid id);

    void Add(Anniversary item);

    void Update(Anniversary item);

    void Remove(Guid id);
}
