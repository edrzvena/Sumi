using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface IStrokeSampleRepository
{
    Task<IReadOnlyList<StrokeSample>> GetAllAsync();

    Task<IReadOnlyList<StrokeSample>> GetByWriterAsync(string writer);

    void Add(StrokeSample sample);
}
