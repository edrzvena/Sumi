using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class LessonService(ILessonRepository lessons, ICharacterRepository characters) : ILessonService
{
    public IReadOnlyList<StageDto> GetStages()
    {
        var byStage = lessons.GetAll().ToLookup(
            l => l.Stage,
            l => new LessonSummaryDto(l.Slug, l.Title, IsReviewed(l), ToDtos(l.Letters), ToDtos(l.Quiz)));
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
        return new LessonDto(
            lesson.Slug,
            lesson.Title,
            IsReviewed(lesson),
            lesson.Letters.Select(ToLetter).ToList(),
            ToDtos(lesson.Quiz),
            upToThis.Append(lesson).SelectMany(l => l.Quiz).Select(q => q.Sound).Distinct().ToList(),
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
            character.PrintDiffers ? character.PrintNote : null);
    }

    private static bool IsReviewed(Lesson lesson) => lesson.Status == ContentStatus.Reviewed;

    private static IReadOnlyList<ReadingDto> ToDtos(IReadOnlyList<Reading> readings) =>
        readings.Select(r => new ReadingDto(r.Text, r.Sound)).ToList();
}
