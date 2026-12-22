using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Infrastructure.Data;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync() => dbContext.SaveChangesAsync();
}
