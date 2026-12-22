using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>The taught kanji, grouped into lessons per JLPT level, produced by tools/Sumi.DataPipeline.</summary>
/// <param name="Source">Where the data comes from.</param>
public sealed record KanjiSeedFile(string Source, int Stage, ContentStatus Status, IReadOnlyList<KanjiSeedFile.KanjiLesson> Lessons)
{
    /// <param name="Level">Estimated JLPT level, from 5 (easiest) to 1.</param>
    public sealed record KanjiLesson(int Level, IReadOnlyList<Kanji> Kanji);

    public IReadOnlyList<Lesson> ToLessons() => Lessons
        .GroupBy(l => l.Level)
        .SelectMany(level => level.Select((lesson, i) => ToLesson(lesson, $"n{level.Key}-kanji-{i + 1}")))
        .ToList();

    private Lesson ToLesson(KanjiLesson lesson, string slug)
    {
        var letters = lesson.Kanji.Select(k => new Reading(k.Char, k.Meaning, ReadingKind.Meaning)).ToList();
        var words = lesson.Kanji.SelectMany(k => k.Words)
            .Select(w => new Reading(w.Written, w.Reading, ReadingKind.Word, w.Meaning ?? string.Join(", ", w.MeaningsEn.Take(2))));
        return new Lesson
        {
            Slug = slug,
            Stage = Stage,
            Level = lesson.Level,
            Status = Status,
            Letters = letters,
            Quiz = [.. letters, .. words],
        };
    }
}
