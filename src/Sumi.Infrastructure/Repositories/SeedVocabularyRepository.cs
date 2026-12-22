using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Serves the vocabulary lessons straight from the embedded seed file. Register as a singleton.</summary>
public sealed class SeedVocabularyRepository : IVocabularyRepository
{
    private readonly IReadOnlyList<VocabularyLesson> _lessons = SeedData.Vocabulary();

    public IReadOnlyList<VocabularyLesson> GetAll() => _lessons;
}
