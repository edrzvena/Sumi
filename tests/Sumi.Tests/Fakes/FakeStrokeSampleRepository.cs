using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Tests.Fakes;

/// <summary>In-memory samples; added ones become visible only once saved, like in a database.</summary>
public sealed class FakeStrokeSampleRepository : IStrokeSampleRepository, IUnitOfWork
{
    private readonly List<StrokeSample> _added = [];

    public List<StrokeSample> Saved { get; } = [];

    public Task<IReadOnlyList<StrokeSample>> GetAllAsync() => Task.FromResult<IReadOnlyList<StrokeSample>>(Saved);

    public Task<IReadOnlyList<StrokeSample>> GetByWriterAsync(string writer) =>
        Task.FromResult<IReadOnlyList<StrokeSample>>(Saved.Where(s => s.Writer == writer).ToList());

    public void Add(StrokeSample sample) => _added.Add(sample);

    public Task SaveChangesAsync()
    {
        Saved.AddRange(_added);
        _added.Clear();
        return Task.CompletedTask;
    }
}
