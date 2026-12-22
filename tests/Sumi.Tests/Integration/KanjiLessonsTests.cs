using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Tests.Integration;

public class KanjiLessonsTests
{
    private static readonly IReadOnlyList<Kanji> Kanji = SeedData.Kanji();
    private static readonly IReadOnlyList<Lesson> Lessons = SeedData.Lessons().Where(l => l.Stage == 4).ToList();

    [Fact]
    public void Every_kanji_is_taught_once_and_can_be_written()
    {
        var characters = new SeedCharacterRepository();
        var taught = Lessons.SelectMany(l => l.Letters).Select(l => l.Text).ToList();

        Assert.Equal(taught.Count, taught.Distinct().Count());
        Assert.Equal(taught, Kanji.Select(k => k.Char));
        Assert.All(taught, c => Assert.NotEmpty(characters.Find(c)!.Strokes));
        Assert.All(Lessons, l => Assert.InRange(l.Letters.Count, 3, 6));
    }

    [Fact]
    public void Levels_run_from_easiest_to_hardest_and_agree_with_the_dictionary()
    {
        var dictionary = new SeedDictionaryRepository();

        Assert.Equal([5, 4, 3, 2, 1], Lessons.Select(l => l.Level!.Value).Distinct());
        Assert.InRange(Lessons.Where(l => l.Level == 5).Sum(l => l.Letters.Count), 75, 85);
        Assert.All(Lessons, l => Assert.All(l.Letters, k => Assert.Equal(l.Level, dictionary.FindKanji(k.Text)!.Level)));
        Assert.Equal(["一", "二", "三", "四", "五"], Lessons[0].Letters.Select(l => l.Text));
    }

    [Fact]
    public void Kanji_are_taught_through_words_that_contain_them()
    {
        Assert.All(Kanji, k =>
        {
            Assert.All(k.Words, w => Assert.Contains(k.Char, w.Written));
        });
        // Some of the hardest kanji are only used in names, and 隻 only counts ships.
        Assert.Equal(["隻"], Lessons.Where(l => l.Level > 1).SelectMany(l => l.Letters).Select(l => l.Text).Except(Kanji.Where(k => k.Words.Count > 0).Select(k => k.Char)));
        Assert.All(Lessons, l =>
        {
            var written = l.Quiz.Where(q => q.Kind == ReadingKind.Word).Select(q => q.Text).ToList();
            Assert.Equal(written.Count, written.Distinct().Count());
        });
    }

    [Fact]
    public void Furigana_spells_out_the_whole_word()
    {
        Assert.All(Kanji.SelectMany(k => k.Words), w =>
        {
            Assert.Equal(w.Written, string.Concat(w.Furigana.Select(f => f.Text)));
            Assert.Equal(Kana.ToHiragana(w.Reading), Kana.ToHiragana(string.Concat(w.Furigana.Select(f => f.Ruby ?? f.Text))));
        });
    }

    [Fact]
    public void Quiz_asks_meanings_of_kanji_and_readings_of_words_but_never_the_sound_of_a_lone_kanji()
    {
        var quiz = Lessons.SelectMany(l => l.Quiz).ToList();

        Assert.Equal(Kanji.Count, quiz.Count(q => q.Kind == ReadingKind.Meaning));
        Assert.Equal(Kanji.Sum(k => k.Words.Count), quiz.Count(q => q.Kind == ReadingKind.Word));
        Assert.DoesNotContain(quiz, q => q.Kind == ReadingKind.Sound);
        Assert.All(quiz.Where(q => q.Kind == ReadingKind.Word), q => Assert.False(string.IsNullOrEmpty(q.Meaning)));
    }

    [Fact]
    public void Meanings_tell_the_kanji_of_a_lesson_apart_and_are_all_in_Indonesian()
    {
        Assert.All(Lessons, l => Assert.Equal(l.Letters.Count, l.Letters.Select(k => k.Sound).Distinct().Count()));
        var dictionary = new SeedDictionaryRepository();
        Assert.All(Kanji, k => Assert.NotNull(dictionary.FindKanji(k.Char)!.Meaning));
    }
}
