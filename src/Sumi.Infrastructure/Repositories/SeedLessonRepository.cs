using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Serves lessons straight from the embedded seed files. Register as a singleton.</summary>
public sealed class SeedLessonRepository : ILessonRepository
{
    private readonly IReadOnlyList<Lesson> _lessons = SeedData.HiraganaLessons();

    public IReadOnlyList<Lesson> GetAll() => _lessons;
}
