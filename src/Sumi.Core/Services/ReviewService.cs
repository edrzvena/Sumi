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
    private readonly ICharacterRepository _characters;
    private readonly IDictionaryRepository _dictionary;
    private readonly FsrsScheduler _scheduler;
    private readonly ReviewOptions _options;
    private readonly TimeProvider _time;
    private readonly Dictionary<(string Text, bool IsWord), Taught> _taught;
    private readonly ILookup<(string Script, string Sound), string> _bySound;
    private readonly IReadOnlyList<ReadingDto> _readings;

    public ReviewService(
        ILessonRepository lessons,
        ICharacterRepository characters,
        IDictionaryRepository dictionary,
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
        _taught = lessons.GetAll()
            .SelectMany(l => l.Letters.Concat(l.Quiz), (l, r) => new Taught(r, scripts[l.Stage], l))
            .DistinctBy(t => t.Key)
            .ToDictionary(t => t.Key);
        _bySound = _taught.Values.ToLookup(t => (t.Script, t.Reading.Sound), t => t.Reading.Text);
        _readings = lessons.GetAll().SelectMany(l => l.Quiz).Distinct().Select(q => q.ToDto()).ToList();
    }

    public bool IsKnown(string item, ReviewKind kind) => Find(item, kind == ReviewKind.Word) is not null;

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

    public ReviewCardsDto GetCards(IReadOnlyList<string> items, IReadOnlyList<string> words) => new(
        items.Select(i => (i, IsWord: false)).Concat(words.Select(w => (w, IsWord: true)))
            .Select(key => Find(key.Item1, key.IsWord))
            .OfType<Taught>()
            .Select(ToCard)
            .ToList(),
        _readings);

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
            sound,
            kind,
            meaning,
            taught.Script,
            isAmbiguous ? string.Join(" ", taught.Lesson!.Letters.Select(l => l.Text).Where(l => l != text)) : null,
            kind == ReadingKind.Word ? [] : _characters.Find(text)?.Strokes.Select(s => s.ToDtos()).ToList() ?? []);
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

    private sealed record Taught(Reading Reading, string Script, Lesson? Lesson)
    {
        /// <summary>A kanji and a word can be written the same way.</summary>
        public (string Text, bool IsWord) Key => (Reading.Text, Reading.Kind == ReadingKind.Word);
    }
}
