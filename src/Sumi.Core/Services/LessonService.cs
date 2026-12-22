using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class LessonService(ILessonRepository lessons, ICharacterRepository characters, IKanjiRepository kanji) : ILessonService
{
    private const int MaxKnownLessons = 30; // all of the kana before a lesson, but not thousands of kanji

    public IReadOnlyList<StageDto> GetStages(int level)
    {
        var byStage = lessons.GetAll().Where(l => l.Level is null || l.Level == level).ToLookup(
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
        var next = all.ElementAtOrDefault(upToThis.Count + 1);
        var kinds = lesson.Quiz.Select(q => q.Kind).ToHashSet();
        return new LessonDto(
            lesson.Slug,
            IsReviewed(lesson),
            lesson.Letters.Select(ToLetter).ToList(),
            ToDtos(lesson.Quiz),
            ToDtos(upToThis.Append(lesson).TakeLast(MaxKnownLessons).SelectMany(l => l.Quiz).Where(q => kinds.Contains(q.Kind)).Distinct()),
            next?.Level is not null && lesson.Level is null ? null : next?.Slug);
    }

    private LessonLetterDto ToLetter(Reading letter)
    {
        var character = characters.Find(letter.Text)
            ?? throw new InvalidOperationException($"Lesson letter '{letter.Text}' has no stroke data.");
        return new LessonLetterDto(
            character.Char,
            letter.Sound,
            letter.Kind,
            character.Strokes.Select(s => s.ToDtos()).ToList(),
            character.PrintDiffers ? character.PrintNote : null,
            kanji.Find(letter.Text)?.Words.Select(w => w.ToDto()).ToList() ?? []);
    }

    private static bool IsReviewed(Lesson lesson) => lesson.Status == ContentStatus.Reviewed;

    private static IReadOnlyList<ReadingDto> ToDtos(IEnumerable<Reading> readings) =>
        readings.Select(r => r.ToDto()).ToList();
}
