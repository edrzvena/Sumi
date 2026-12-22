using Microsoft.EntityFrameworkCore;
using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data;

namespace Sumi.Infrastructure.Repositories;

public sealed class StrokeSampleRepository(AppDbContext dbContext) : IStrokeSampleRepository
{
    public async Task<IReadOnlyList<StrokeSample>> GetAllAsync() =>
        await dbContext.StrokeSamples.AsNoTracking().OrderBy(s => s.Id).ToListAsync();

    public async Task<IReadOnlyList<StrokeSample>> GetByWriterAsync(string writer) =>
        await dbContext.StrokeSamples.AsNoTracking().Where(s => s.Writer == writer).ToListAsync();

    public void Add(StrokeSample sample) => dbContext.StrokeSamples.Add(sample);
}
