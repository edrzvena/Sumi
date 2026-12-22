using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class LessonService(ILessonRepository lessons, ICharacterRepository characters, IKanjiRepository kanji) : ILessonService
{
    public IReadOnlyList<StageDto> GetStages()
    {
        var byStage = lessons.GetAll().ToLookup(
            l => l.Stage,
            l => new LessonSummaryDto(l.Slug, IsReviewed(l), ToDtos(l.Letters), ToDtos(l.Quiz)));
        return lessons.GetStages()
            .Select(s => new StageDto(s.Order, s.Title, s.Achievement, byStage[s.Order].ToList()))
            .ToList();
    }

    public LessonDto? Get(string slug)
    {
        var all = lessons.GetAll();
        var upToThis = all.TakeWhile(l => l.Slug != slug).ToList();
        if (upToThis.Count == all.Count)
            return null;

        var lesson = all[upToThis.Count];
        var kinds = lesson.Quiz.Select(q => q.Kind).ToHashSet();
        return new LessonDto(
            lesson.Slug,
            IsReviewed(lesson),
            lesson.Letters.Select(ToLetter).ToList(),
            ToDtos(lesson.Quiz),
            ToDtos(upToThis.Append(lesson).SelectMany(l => l.Quiz).Where(q => kinds.Contains(q.Kind)).Distinct()),
            all.ElementAtOrDefault(upToThis.Count + 1)?.Slug);
    }

    private LessonLetterDto ToLetter(Reading letter)
    {
        var character = characters.Find(letter.Text)
            ?? throw new InvalidOperationException($"Lesson letter '{letter.Text}' has no stroke data.");
        return new LessonLetterDto(
            character.Char,
            letter.Sound,
            character.Strokes.Select(s => s.ToDtos()).ToList(),
            character.PrintDiffers ? character.PrintNote : null,
            kanji.Find(letter.Text)?.Words.Select(ToDto).ToList() ?? []);
    }

    private static bool IsReviewed(Lesson lesson) => lesson.Status == ContentStatus.Reviewed;

    private static WordDto ToDto(Word word) => new(
        word.Written,
        word.Reading,
        word.Meaning,
        word.Furigana.Select(f => new FuriganaPartDto(f.Text, f.Ruby)).ToList());

    private static IReadOnlyList<ReadingDto> ToDtos(IEnumerable<Reading> readings) =>
        readings.Select(r => r.ToDto()).ToList();
}
