using System.Text.RegularExpressions;
using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

/// <summary>Holds no learner data. Register as a singleton.</summary>
public sealed class DictionaryService : IDictionaryService
{
    private const int MaxKanji = 60;
    private const int MaxWords = 20;
    private const int MaxCandidates = 10;
    private const int WordsPerReading = 4;
    private const int WordsInPractice = 3;

    private readonly IDictionaryRepository _dictionary;
    private readonly ICharacterRepository _characters;
    private readonly KanjiRecognizer _recognizer;
    private readonly Dictionary<string, (string Slug, string Sound)> _kana;
    private readonly Dictionary<string, string> _syllables;
    private readonly Dictionary<string, KanjiPartDto> _parts;

    public DictionaryService(
        IDictionaryRepository dictionary, ICharacterRepository characters, ILessonRepository lessons, KanjiRecognizer recognizer)
    {
        _dictionary = dictionary;
        _characters = characters;
        _recognizer = recognizer;
        _kana = lessons.GetAll()
            .SelectMany(l => l.Letters.Where(r => r.Kind == ReadingKind.Sound), (l, r) => (r.Text, l.Slug, r.Sound))
            .ToDictionary(k => k.Text, k => (k.Slug, k.Sound));
        _syllables = lessons.GetAll()
            .SelectMany(l => l.Quiz)
            .Where(r => r.Kind == ReadingKind.Sound)
            .DistinctBy(r => r.Text)
            .ToDictionary(r => r.Text, r => r.Sound);
        Parts = dictionary.Parts.Select(p => new KanjiPartDto(p.Key, p.Display, p.StrokeCount)).ToList();
        _parts = Parts.ToDictionary(p => p.Key);
    }

    public IReadOnlyList<KanjiPartDto> Parts { get; }

    public KanjiPageDto? GetKanji(string character)
    {
        if (_dictionary.FindKanji(character) is not { } kanji)
            return null;

        // The kanji as a word of its own comes first, then words from the lessons, then by how common they are.
        var words = _dictionary.WordsWith(character)
            .OrderBy(w => w.Written == character ? 0 : w.Meaning is not null ? 1 : 2)
            .ToLookup(w => ReadingIn(w, kanji));
        return new KanjiPageDto(
            kanji.Char,
            kanji.DisplayMeaning(),
            kanji.Meaning is not null,
            kanji.StrokeCount,
            kanji.Grade,
            kanji.OldJlptLevel,
            Readings(kanji, words),
            ToDtos(words[WholeWord]),
            ToDtos(words[Irregular]),
            kanji.Parts.Select(p => _parts[p]).ToList(),
            _characters.Find(character)?.Strokes.Select(s => s.ToDtos()).ToList() ?? []);
    }

    public LessonDto? GetPractice(string character)
    {
        if (_dictionary.FindKanji(character) is not { } kanji || _characters.Find(character) is not { } reference)
            return null;

        var letter = new LessonLetterDto(
            kanji.Char,
            kanji.DisplayMeaning() ?? kanji.Char,
            ReadingKind.Meaning,
            reference.Strokes.Select(s => s.ToDtos()).ToList(),
            null,
            _dictionary.WordsWith(character).Take(WordsInPractice).Select(w => w.ToDto()).ToList());
        return new LessonDto(kanji.Char, IsReviewed: false, [letter], [], [], null);
    }

    public DictionaryResultsDto Search(string text, string? reading)
    {
        text = text.Trim().ToLowerInvariant();
        var kana = Kana.ToHiragana((reading ?? text).Trim());

        var kanji = _dictionary.Kanji
            .Select(k => (Kanji: k, Rank: Rank(k, text, kana)))
            .Where(k => k.Rank < NoMatch)
            .OrderBy(k => k.Rank)
            .Take(MaxKanji)
            .Select(k => ToSummary(k.Kanji));
        var words = _dictionary.Words
            .Select(w => (Word: w, Rank: Rank(w, text, kana)))
            .Where(w => w.Rank < NoMatch)
            .OrderBy(w => w.Rank)
            .Take(MaxWords)
            .Select(w => w.Word.ToDto());
        return new DictionaryResultsDto(kanji.ToList(), words.ToList());
    }

    public PartsResultDto FindByParts(IReadOnlyList<string> parts)
    {
        var found = _dictionary.Kanji.Where(k => parts.All(k.Parts.Contains)).ToList();
        return new PartsResultDto(
            // Sorting keeps the most used kanji first among those with as many strokes.
            found.OrderBy(k => k.StrokeCount).Take(MaxKanji).Select(ToSummary).ToList(),
            found.Count,
            found.SelectMany(k => k.Parts).Distinct().ToList());
    }

    public IReadOnlyList<KanjiSummaryDto> Recognize(IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes) =>
        _recognizer.Recognize(strokes.Select(s => s.ToEntities()).ToList(), MaxCandidates * 2)
            .Select(ToSummary)
            .OfType<KanjiSummaryDto>()
            .Take(MaxCandidates)
            .ToList();

    // Readings

    private const string WholeWord = "whole";
    private const string Irregular = "irregular";

    /// <summary>The stem of the reading a word uses, or one of the two special groups.</summary>
    private static string ReadingIn(DictionaryWord word, DictionaryKanji kanji)
    {
        var part = word.Furigana.FirstOrDefault(f => f.Text == kanji.Char);
        if (part?.Ruby is null)
            return WholeWord;
        return ReadingMatcher.Find(Kana.ToHiragana(part.Ruby), [.. kanji.Kunyomi, .. kanji.Onyomi]) is { } reading
            ? ReadingMatcher.Stem(reading)
            : Irregular;
    }

    /// <summary>Readings that differ only in okurigana are shown once.</summary>
    private List<KanjiReadingDto> Readings(DictionaryKanji kanji, ILookup<string, DictionaryWord> words)
    {
        var all = kanji.Onyomi.Select(r => (Shown: r, IsChinese: true))
            .Concat(kanji.Kunyomi.Select(r => (Shown: ReadingMatcher.Stem(r), IsChinese: false)))
            .DistinctBy(r => ReadingMatcher.Stem(r.Shown));
        return all.Select(r =>
        {
            var stem = ReadingMatcher.Stem(r.Shown);
            var latin = Kana.ToLatin(stem, _syllables);
            if (r.IsChinese)
                latin = latin.Replace("ou", "ō").Replace("uu", "ū");
            return new KanjiReadingDto(r.Shown, latin, r.IsChinese, ToDtos(words[stem]));
        }).ToList();
    }

    private static List<WordDto> ToDtos(IEnumerable<DictionaryWord> words) =>
        words.Take(WordsPerReading).Select(w => w.ToDto()).ToList();

    // Search

    private const int NoMatch = 100;

    private static int Rank(DictionaryKanji kanji, string text, string kana)
    {
        if (text.Contains(kanji.Char))
            return 0;
        if (kanji.Onyomi.Concat(kanji.Kunyomi).Any(r => ReadingMatcher.Stem(r) == kana || Kana.ToHiragana(r.Replace(".", "").Trim('-')) == kana))
            return 1;
        return RankMeaning(kanji.Meaning, kanji.MeaningsEn, text);
    }

    private static int Rank(DictionaryWord word, string text, string kana)
    {
        var reading = Kana.ToHiragana(word.Reading);
        if (word.Written == text || reading == kana)
            return 0;
        if (word.Written.StartsWith(text))
            return 1;
        if (kana.Length > 1 && reading.StartsWith(kana))
            return 4;
        if (word.Written.Contains(text))
            return 5;
        return RankMeaning(word.Meaning, word.MeaningsEn, text);
    }

    private static int RankMeaning(string? meaning, IReadOnlyList<string> meaningsEn, string text)
    {
        var translated = meaning?.Split(", ") ?? [];
        if (translated.Contains(text, StringComparer.OrdinalIgnoreCase))
            return 1;
        if (meaningsEn.Any(m => m.Equals(text, StringComparison.OrdinalIgnoreCase) || m.Equals($"to {text}", StringComparison.OrdinalIgnoreCase)))
            return 2;
        return translated.Concat(meaningsEn).Any(m => HasWord(m, text)) ? 6 : NoMatch;
    }

    private static bool HasWord(string meaning, string text) =>
        meaning.Contains(text, StringComparison.OrdinalIgnoreCase)
        && Regex.IsMatch(meaning, $@"\b{Regex.Escape(text)}\b", RegexOptions.IgnoreCase);

    private static KanjiSummaryDto ToSummary(DictionaryKanji kanji) =>
        new(kanji.Char, kanji.DisplayMeaning(), kanji.Meaning is not null, kanji.StrokeCount, null);

    private KanjiSummaryDto? ToSummary(string character)
    {
        if (_dictionary.FindKanji(character) is { } kanji)
            return ToSummary(kanji);
        return _kana.TryGetValue(character, out var kana)
            ? new KanjiSummaryDto(character, kana.Sound, true, _characters.Find(character)!.StrokeCount, kana.Slug)
            : null;
    }
}
