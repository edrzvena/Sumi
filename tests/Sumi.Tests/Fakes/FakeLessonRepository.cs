using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Tests.Fakes;

public sealed class FakeLessonRepository(params Lesson[] lessons) : ILessonRepository
{
    public IReadOnlyList<Lesson> GetAll() => lessons;

    public IReadOnlyList<Stage> GetStages() => lessons
        .Select(l => l.Stage)
        .Distinct()
        .Select(order => new Stage { Order = order, Title = $"Tahap {order}", Achievement = "" })
        .ToList();
}
