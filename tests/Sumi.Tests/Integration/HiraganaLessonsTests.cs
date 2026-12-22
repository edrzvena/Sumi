using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Integration;

public class HiraganaLessonsTests
{
    [Fact]
    public void Lessons_teach_every_basic_voiced_and_joining_hiragana_once()
    {
        string[] notTaught = ["ぁ", "ぃ", "ぅ", "ぇ", "ぉ", "ゎ"]; // only used in loanwords
        var expected = SeedData.Hiragana().Select(c => c.Char).Except(notTaught).Order();

        Assert.Equal(expected, SeedData.HiraganaLessons().SelectMany(l => l.Letters).Select(l => l.Text).Order());
    }

    [Fact]
    public void Every_lesson_ends_with_a_quiz_and_every_syllable_is_asked_once()
    {
        var lessons = SeedData.HiraganaLessons();
        var asked = lessons.SelectMany(l => l.Quiz).Select(q => q.Text).ToList();

        Assert.All(lessons, l => Assert.NotEmpty(l.Quiz));
        Assert.Equal(71 + 33, asked.Count);
        Assert.Equal(asked.Count, asked.Distinct().Count());
    }

    [Fact]
    public void Lesson_slugs_are_unique()
    {
        var slugs = SeedData.HiraganaLessons().Select(l => l.Slug).ToList();
        Assert.Equal(slugs.Count, slugs.Distinct().Count());
    }
}
