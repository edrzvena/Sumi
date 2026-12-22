using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Integration;

public class KanjiLessonsTests
{
    private static readonly IReadOnlyList<Kanji> Kanji = SeedData.Kanji();
    private static readonly IReadOnlyList<Lesson> Lessons = SeedData.Lessons().Where(l => l.Stage == 4).ToList();

    [Fact]
    public void Every_kanji_is_taught_once_and_can_be_written()
    {
        var writable = SeedData.Characters().Where(c => c.Script == Script.Kanji).Select(c => c.Char).ToHashSet();
        var taught = Lessons.SelectMany(l => l.Letters).Select(l => l.Text).ToList();

        Assert.Equal(103, taught.Distinct().Count());
        Assert.Equal(taught, Kanji.Select(k => k.Char));
        Assert.True(writable.SetEquals(taught));
        Assert.All(Lessons, l => Assert.InRange(l.Letters.Count, 3, 6));
    }

    [Fact]
    public void Kanji_are_taught_through_words_that_contain_them()
    {
        Assert.All(Kanji, k =>
        {
            Assert.NotEmpty(k.Words);
            Assert.All(k.Words, w => Assert.Contains(k.Char, w.Written));
        });
        var written = Kanji.SelectMany(k => k.Words).Select(w => w.Written).ToList();
        Assert.Equal(written.Count, written.Distinct().Count());
    }

    [Fact]
    public void Furigana_spells_out_the_whole_word()
    {
        Assert.All(Kanji.SelectMany(k => k.Words), w =>
        {
            Assert.Equal(w.Written, string.Concat(w.Furigana.Select(f => f.Text)));
            Assert.Equal(w.Reading, string.Concat(w.Furigana.Select(f => f.Ruby ?? f.Text)));
        });
    }

    [Fact]
    public void Quiz_asks_meanings_of_kanji_and_readings_of_words_but_never_the_sound_of_a_lone_kanji()
    {
        var quiz = Lessons.SelectMany(l => l.Quiz).ToList();

        Assert.Equal(103, quiz.Count(q => q.Kind == ReadingKind.Meaning));
        Assert.Equal(Kanji.Sum(k => k.Words.Count), quiz.Count(q => q.Kind == ReadingKind.Word));
        Assert.DoesNotContain(quiz, q => q.Kind == ReadingKind.Sound);
        Assert.All(quiz.Where(q => q.Kind == ReadingKind.Word), q => Assert.False(string.IsNullOrEmpty(q.Meaning)));
    }

    [Fact]
    public void Meanings_tell_kanji_apart()
    {
        Assert.Equal(103, Kanji.Select(k => k.Meaning).Distinct().Count());
    }
}
