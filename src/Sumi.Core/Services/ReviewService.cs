using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;
using Sumi.Core.Options;

namespace Sumi.Core.Services;

/// <summary>Holds no learner data: the caller keeps the memory state. Register as a singleton.</summary>
public sealed class ReviewService : IReviewService
{
    private const int NearbyLessons = 2;

    private readonly ICharacterRepository _characters;
    private readonly IDictionaryRepository _dictionary;
    private readonly FsrsScheduler _scheduler;
    private readonly ReviewOptions _options;
    private readonly TimeProvider _time;
    private readonly Dictionary<(string Text, bool IsWord), Taught> _taught;
    private readonly ILookup<(string Script, string Sound), string> _bySound;
    private readonly IReadOnlyList<Lesson> _lessons;
    private readonly IReadOnlyList<VocabularyLesson> _vocabularyLessons;
    private readonly Dictionary<string, (DictionaryWord Word, int Lesson)> _vocabulary;
    private readonly int _firstKanjiLesson;

    public ReviewService(
        ILessonRepository lessons,
        ICharacterRepository characters,
        IDictionaryRepository dictionary,
        IVocabularyRepository vocabulary,
        FsrsScheduler scheduler,
        ReviewOptions options,
        TimeProvider time)
    {
        _characters = characters;
        _dictionary = dictionary;
        _scheduler = scheduler;
        _options = options;
        _time = time;

        var scripts = lessons.GetStages().ToDictionary(s => s.Order, s => s.Title.ToLowerInvariant());
        _lessons = lessons.GetAll();
        _firstKanjiLesson = _lessons.TakeWhile(l => l.Level is null).Count();
        _taught = _lessons
            .SelectMany((l, i) => l.Letters.Concat(l.Quiz).Select(r => new Taught(r, scripts[l.Stage], i)))
            .DistinctBy(t => t.Key)
            .ToDictionary(t => t.Key);
        _bySound = _taught.Values.ToLookup(t => (t.Script, t.Reading.Sound), t => t.Reading.Text);
        _vocabularyLessons = vocabulary.GetAll();
        _vocabulary = _vocabularyLessons
            .SelectMany((l, i) => l.Words.Select(w => (w.Word, Lesson: i)))
            .ToDictionary(w => w.Word.Id);
    }

    public bool IsKnown(string item, ReviewKind kind) =>
        kind == ReviewKind.Vocabulary ? _vocabulary.ContainsKey(item) : Find(item, kind == ReviewKind.Word) is not null;

    public IReadOnlyList<ScheduledReviewDto> Schedule(IReadOnlyList<ReviewResultDto> results)
    {
        var now = _time.GetUtcNow();
        return results.Select(result =>
        {
            var previous = result.Memory is { } m ? new MemoryState(m.Stability, m.Difficulty, m.ReviewedAt) : null;
            var memory = _scheduler.Review(previous, Rate(result), now);
            return new ScheduledReviewDto(
                result.Item,
                result.Kind,
                new MemoryDto(memory.Stability, memory.Difficulty, memory.ReviewedAt),
                now.AddDays(_scheduler.IntervalDays(memory)));
        }).ToList();
    }

    public ReviewCardsDto GetCards(IReadOnlyList<string> items, IReadOnlyList<string> words, IReadOnlyList<string> vocabulary)
    {
        var taught = items.Select(i => Find(i, false)).Concat(words.Select(w => Find(w, true))).OfType<Taught>().ToList();
        var chosen = vocabulary.Where(_vocabulary.ContainsKey).Select(id => _vocabulary[id]).ToList();
        return new ReviewCardsDto(
            [.. taught.Select(ToCard), .. chosen.Select(v => ToCard(v.Word))],
            [
                .. Nearby(_lessons, taught.Select(t => t.Lesson ?? _firstKanjiLesson)).SelectMany(l => l.Quiz).Distinct().Select(q => q.ToDto()),
                .. Nearby(_vocabularyLessons, chosen.Select(v => v.Lesson)).SelectMany(l => l.Words).Select(w => w.Word.ToReading()),
            ]);
    }

    private static IEnumerable<T> Nearby<T>(IReadOnlyList<T> lessons, IEnumerable<int> indexes) => indexes
        .SelectMany(i => Enumerable.Range(i - NearbyLessons, 2 * NearbyLessons + 1))
        .Distinct()
        .Where(i => i >= 0 && i < lessons.Count)
        .Select(i => lessons[i]);

    /// <summary>Kanji that no lesson teaches can come from the dictionary.</summary>
    private Taught? Find(string item, bool isWord)
    {
        if (_taught.TryGetValue((item, isWord), out var taught))
            return taught;
        return !isWord && _dictionary.FindKanji(item)?.DisplayMeaning() is { } meaning
            ? new Taught(new Reading(item, meaning, ReadingKind.Meaning), "kanji", null)
            : null;
    }

    private ReviewCardDto ToCard(Taught taught)
    {
        var (text, sound, kind, meaning) = taught.Reading;
        var isAmbiguous = kind == ReadingKind.Sound && _bySound[(taught.Script, sound)].Count() > 1;
        return new ReviewCardDto(
            text,
            text,
            sound,
            kind,
            meaning,
            taught.Script,
            isAmbiguous ? string.Join(" ", _lessons[taught.Lesson!.Value].Letters.Select(l => l.Text).Where(l => l != text)) : null,
            null,
            kind == ReadingKind.Word ? [] : _characters.Find(text)?.Strokes.Select(s => s.ToDtos()).ToList() ?? []);
    }

    private static ReviewCardDto ToCard(DictionaryWord word)
    {
        var reading = word.ToReading();
        return new ReviewCardDto(word.Id, reading.Text, reading.Sound, reading.Kind, null, "kata", null, reading.Furigana, []);
    }

    private ReviewRating Rate(ReviewResultDto result)
    {
        if (!result.Passed)
            return ReviewRating.Again;
        if (result.HadMistake)
            return ReviewRating.Hard;

        // Multiple choice can be guessed, so a quick answer there proves little.
        var strokes = _characters.Find(result.Item)?.StrokeCount ?? 0;
        var isQuick = result.Seconds <= _options.EasyBaseSeconds + _options.EasySecondsPerStroke * strokes;
        return result.Kind == ReviewKind.Write && isQuick ? ReviewRating.Easy : ReviewRating.Good;
    }

    /// <param name="Lesson">Position of its lesson, or null for a kanji from the dictionary.</param>
    private sealed record Taught(Reading Reading, string Script, int? Lesson)
    {
        /// <summary>A kanji and a word can be written the same way.</summary>
        public (string Text, bool IsWord) Key => (Reading.Text, Reading.Kind == ReadingKind.Word);
    }
}
