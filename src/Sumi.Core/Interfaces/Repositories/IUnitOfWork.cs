namespace Sumi.Core.Interfaces.Repositories;

public interface IUnitOfWork
{
    Task SaveChangesAsync();
}
