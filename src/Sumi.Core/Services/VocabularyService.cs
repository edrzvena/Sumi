using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class VocabularyService(IVocabularyRepository vocabulary) : IVocabularyService
{
    private const int NearbySentences = 12;

    public IReadOnlyList<VocabularyTopicDto> GetTopics(int level) =>
        vocabulary.GetAll()
            .Where(l => l.Level == level)
            .GroupBy(l => l.Topic, l => new VocabularyLessonSummaryDto(l.Slug, l.Words.Count))
            .Select(g => new VocabularyTopicDto(g.Key, g.ToList()))
            .ToList();

    public VocabularyLessonDto? Get(string slug)
    {
        var all = vocabulary.GetAll();
        var index = all.TakeWhile(l => l.Slug != slug).Count();
        if (index == all.Count)
            return null;

        var lesson = all[index];
        var words = all.Skip(index - 1).Take(3).SelectMany(l => l.Words).Select(w => w.Word.ToReading());
        // The harder levels have few sentences, so these can come from further away.
        var sentences = all
            .Select((l, i) => (Lesson: l, Distance: Math.Abs(i - index)))
            .OrderBy(l => l.Distance)
            .SelectMany(l => l.Lesson.Words)
            .Select(w => w.Example)
            .OfType<Sentence>()
            .DistinctBy(s => s.Id)
            .Take(NearbySentences)
            .Select(s => s.ToReading());
        return new VocabularyLessonDto(
            lesson.Slug,
            lesson.Level,
            lesson.Topic,
            lesson.Words.Select(w => new VocabularyWordDto(w.Word.Id, w.Word.ToDto(), w.Example?.ToDto())).ToList(),
            words.Concat(sentences).ToList(),
            all.ElementAtOrDefault(index + 1)?.Slug);
    }
}
