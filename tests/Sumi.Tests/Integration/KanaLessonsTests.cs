using Sumi.Core.Enums;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Integration;

public class KanaLessonsTests
{
    private const int KatakanaOffset = 'ア' - 'あ';

    [Theory]
    [InlineData(1, Script.Hiragana)]
    [InlineData(2, Script.Katakana)]
    public void A_stage_teaches_every_basic_voiced_and_joining_kana_once(int stage, Script script)
    {
        const string notTaught = "ぁぃぅぇぉゎァィゥェォヮ"; // only used in loanwords
        var expected = SeedData.Characters()
            .Where(c => c.Script == script && !notTaught.Contains(c.Char))
            .Select(c => c.Char)
            .Order();

        Assert.Equal(expected, SeedData.Lessons().Where(l => l.Stage == stage).SelectMany(l => l.Letters).Select(l => l.Text).Order());
    }

    [Fact]
    public void Every_lesson_ends_with_a_quiz_and_belongs_to_a_stage()
    {
        var stages = SeedData.Stages().Select(s => s.Order).ToList();

        Assert.All(SeedData.Lessons(), l => Assert.NotEmpty(l.Quiz));
        Assert.All(SeedData.Lessons(), l => Assert.Contains(l.Stage, stages));
    }

    [Fact]
    public void Hiragana_asks_every_syllable_once()
    {
        var asked = SeedData.Lessons().Where(l => l.Stage == 1).SelectMany(l => l.Quiz).Select(q => q.Text).ToList();

        Assert.Equal(71 + 33, asked.Count);
        Assert.Equal(asked.Count, asked.Distinct().Count());
    }

    [Fact]
    public void Katakana_reads_the_same_as_its_hiragana_counterpart()
    {
        var hiragana = SeedData.Lessons().Where(l => l.Stage == 1).SelectMany(l => l.Letters.Concat(l.Quiz)).ToHashSet();
        var katakana = SeedData.Lessons().Where(l => l.Stage == 2).SelectMany(l => l.Letters.Concat(l.Quiz)).ToHashSet();

        Assert.Equal(
            hiragana.OrderBy(r => r.Text, StringComparer.Ordinal),
            katakana
                .Select(r => r with { Text = string.Concat(r.Text.Select(c => (char)(c - KatakanaOffset))) })
                .OrderBy(r => r.Text, StringComparer.Ordinal));
    }

    [Fact]
    public void Katakana_ends_with_telling_look_alikes_apart()
    {
        Assert.Equal(["シ", "ツ", "ソ", "ン"], SeedData.Lessons().Last(l => l.Stage == 2).Quiz.Select(q => q.Text));
    }

    [Fact]
    public void Lesson_slugs_are_unique()
    {
        var slugs = SeedData.Lessons().Select(l => l.Slug).ToList();
        Assert.Equal(slugs.Count, slugs.Distinct().Count());
    }
}
