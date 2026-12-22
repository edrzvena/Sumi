using Sumi.Core.Helpers;

namespace Sumi.Tests.Unit.Helpers;

public class ReadingMatcherTests
{
    [Theory]
    [InlineData("ひと", "ひと")]
    [InlineData("びと", "ひと")]
    [InlineData("じん", "ジン")]
    [InlineData("にん", "ニン")]
    [InlineData("り", "-り")]
    [InlineData("おとな", null)]
    public void Finds_the_reading_a_word_uses(string ruby, string? expected)
    {
        Assert.Equal(expected, ReadingMatcher.Find(ruby, ["ジン", "ニン", "ひと", "-り", "-と"]));
    }

    [Theory]
    [InlineData("がっ", "ガク", "ガク")]
    [InlineData("いっ", "イチ", "イチ")]
    [InlineData("ぱつ", "ハツ", "ハツ")]
    [InlineData("た", "た.べる", "た.べる")]
    [InlineData("たべ", "た.べる", null)]
    public void Allows_for_sound_changes_and_ignores_okurigana(string ruby, string reading, string? expected)
    {
        Assert.Equal(expected, ReadingMatcher.Find(ruby, [reading]));
    }

    [Fact]
    public void An_exact_reading_wins_over_a_changed_one()
    {
        Assert.Equal("ガ", ReadingMatcher.Find("が", ["カ", "ガ"]));
    }
}
