using Microsoft.EntityFrameworkCore;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<WritingAttempt> WritingAttempts => Set<WritingAttempt>();

    public DbSet<StrokeSample> StrokeSamples => Set<StrokeSample>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
