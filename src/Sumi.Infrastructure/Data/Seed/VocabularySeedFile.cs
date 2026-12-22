using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>The vocabulary lessons, produced by tools/Sumi.DataPipeline.</summary>
/// <param name="Source">Where the data comes from.</param>
public sealed record VocabularySeedFile(string Source, IReadOnlyList<VocabularyLesson> Lessons);
