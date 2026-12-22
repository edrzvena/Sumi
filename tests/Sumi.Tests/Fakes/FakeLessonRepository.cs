using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Tests.Fakes;

public sealed class FakeLessonRepository(params Lesson[] lessons) : ILessonRepository
{
    public IReadOnlyList<Lesson> GetAll() => lessons;
}
