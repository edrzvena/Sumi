using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Core.Services;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Integration;

/// <summary>Runs the real kana data through the grader with the real configured thresholds.</summary>
public class KanaGradingTests
{
    private static readonly IReadOnlyList<Character> Kana = SeedData.Characters();
    private static readonly StrokeGrader Grader = new(AppSettings.StrokeGrading());

    public static TheoryData<string> AllKana()
    {
        var data = new TheoryData<string>();
        foreach (var c in SeedData.Characters())
            data.Add(c.Char);
        return data;
    }

    private static Character Get(string ch) => Kana.Single(c => c.Char == ch);

    [Fact]
    public void Seed_covers_basic_voiced_and_small_kana_but_not_obsolete_ones()
    {
        Assert.Equal(81, Kana.Count(c => c.Script == Script.Hiragana));
        Assert.Equal(81, Kana.Count(c => c.Script == Script.Katakana));

        var chars = Kana.Select(c => c.Char).ToHashSet();
        Assert.All("あんがぱゃっアンガパャッ", c => Assert.Contains(c.ToString(), chars));
        Assert.All("ゐゑヰヱ", c => Assert.DoesNotContain(c.ToString(), chars));
    }

    [Fact]
    public void Seed_keeps_the_KanjiVG_strokes_of_a()
    {
        var a = Get("あ");

        Assert.Equal(3, a.StrokeCount);
        Assert.Equal(new StrokePoint(31.01, 33), a.Strokes[0][0]);
        Assert.Equal(new StrokePoint(72.38, 30), a.Strokes[0][^1]);
    }

    [Fact]
    public void Characters_whose_print_form_differs_carry_a_note()
    {
        var flagged = Kana.Where(c => c.PrintDiffers).Select(c => c.Char).Order().ToArray();

        Assert.Equal(["き", "さ", "り"], flagged);
        Assert.All(Kana.Where(c => c.PrintDiffers), c => Assert.False(string.IsNullOrWhiteSpace(c.PrintNote)));
    }

    [Theory]
    [MemberData(nameof(AllKana))]
    public void Reference_strokes_pass_at_every_strictness(string ch)
    {
        var character = Get(ch);

        foreach (var strictness in Enum.GetValues<Strictness>())
        {
            var result = Grader.GradeCharacter(character, character.Strokes, strictness, InputDevice.Touch);
            Assert.True(result.Passed, $"{ch} failed at {strictness}");
        }
    }

    [Theory]
    [MemberData(nameof(AllKana))]
    public void Every_stroke_long_enough_to_have_a_direction_is_caught_when_reversed(string ch)
    {
        var character = Get(ch);
        var minChord = AppSettings.StrokeGrading().AngleMinChordLength;

        for (var i = 0; i < character.StrokeCount; i++)
        {
            var stroke = character.Strokes[i];
            if (StrokeGeometry.Distance(stroke[0], stroke[^1]) < minChord)
                continue;

            var strokes = character.Strokes.ToList();
            strokes[i] = stroke.Reverse().ToList();

            var result = Grader.GradeCharacter(character, strokes, Strictness.Normal, InputDevice.Touch);
            Assert.Equal(StrokeStatus.ReversedDirection, result.Strokes[i].Status);
        }
    }

    [Fact]
    public void Writing_the_second_stroke_of_a_first_is_wrong_order()
    {
        var a = Get("あ");

        var result = Grader.GradeCharacter(a, [a.Strokes[1], a.Strokes[0], a.Strokes[2]], Strictness.Normal, InputDevice.Touch);

        Assert.Equal(StrokeStatus.WrongOrder, result.Strokes[0].Status);
        Assert.Equal(1, result.Strokes[0].MatchedReference);
        Assert.Equal(StrokeStatus.WrongOrder, result.Strokes[1].Status);
        Assert.Equal(0, result.Strokes[1].MatchedReference);
        Assert.Equal(StrokeStatus.Correct, result.Strokes[2].Status);
    }

    [Theory]
    [InlineData("シ", "ツ")]
    [InlineData("ソ", "ン")]
    public void Look_alike_katakana_are_not_accepted_for_each_other(string one, string other)
    {
        foreach (var strictness in Enum.GetValues<Strictness>())
        {
            Assert.False(Grader.GradeCharacter(Get(one), Get(other).Strokes, strictness, InputDevice.Mouse).Passed);
            Assert.False(Grader.GradeCharacter(Get(other), Get(one).Strokes, strictness, InputDevice.Mouse).Passed);
        }
    }
}
