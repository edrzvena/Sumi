using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using static Sumi.Tests.Helpers.Strokes;

namespace Sumi.Tests.Unit.Services;

public class StrokeFeedbackTests
{
    private static readonly StrokeScores AnyScores = new(0, 0, 0, 0, 1);

    private static StrokeResult Result(
        int index, StrokeStatus status, int? matched, MismatchReason? reason = null, double lengthRatio = 1) =>
        new(index, status, matched, reason, AnyScores with { LengthRatio = lengthRatio });

    [Theory]
    [InlineData(20, 30, 90, 30, "dari kiri ke kanan")]
    [InlineData(90, 30, 20, 30, "dari kanan ke kiri")]
    [InlineData(55, 10, 55, 100, "dari atas ke bawah")]
    [InlineData(50, 90, 50, 10, "dari bawah ke atas")]
    [InlineData(20, 20, 80, 80, "dari kiri atas ke kanan bawah")]
    [InlineData(80, 20, 20, 80, "dari kanan atas ke kiri bawah")]
    [InlineData(20, 80, 80, 20, "dari kiri bawah ke kanan atas")]
    public void Reversed_stroke_names_the_direction_of_the_reference(
        double x1, double y1, double x2, double y2, string direction)
    {
        var character = Character(Line((x1, y1), (x2, y2)));

        var message = StrokeFeedback.Describe(Result(0, StrokeStatus.ReversedDirection, 0), character);

        Assert.Equal($"Goresan ke-1 seharusnya ditulis {direction}.", message);
    }

    [Fact]
    public void Reversed_message_counts_strokes_from_one()
    {
        var character = Character(Line((20, 30), (90, 30)), Line((55, 10), (55, 100)));

        var message = StrokeFeedback.Describe(Result(1, StrokeStatus.ReversedDirection, 1), character);

        Assert.Equal("Goresan ke-2 seharusnya ditulis dari atas ke bawah.", message);
    }

    [Fact]
    public void Wrong_order_names_the_stroke_written_and_the_one_expected()
    {
        var character = Character(Line((0, 0), (1, 0)), Line((0, 2), (1, 2)), Line((0, 4), (1, 4)));

        var message = StrokeFeedback.Describe(Result(1, StrokeStatus.WrongOrder, 2), character);

        Assert.Equal("Ini goresan ke-3. Tulis goresan ke-2 dulu.", message);
    }

    [Theory]
    [InlineData(MismatchReason.StartPosition, 1.0, "Goresan ke-1 dimulai terlalu jauh dari titik awalnya.")]
    [InlineData(MismatchReason.EndPosition, 1.0, "Goresan ke-1 berakhir terlalu jauh dari titik akhirnya.")]
    [InlineData(MismatchReason.Length, 0.4, "Goresan ke-1 terlalu pendek.")]
    [InlineData(MismatchReason.Length, 1.8, "Goresan ke-1 terlalu panjang.")]
    [InlineData(MismatchReason.Shape, 1.0, "Bentuk goresan ke-1 belum mirip contohnya.")]
    public void Mismatch_message_follows_its_main_cause(MismatchReason reason, double lengthRatio, string expected)
    {
        var character = Character(Line((20, 30), (90, 30)));

        var message = StrokeFeedback.Describe(Result(0, StrokeStatus.ShapeMismatch, 0, reason, lengthRatio), character);

        Assert.Equal(expected, message);
    }

    [Fact]
    public void Correct_stroke_has_no_message()
    {
        var character = Character(Line((20, 30), (90, 30)));

        Assert.Null(StrokeFeedback.Describe(Result(0, StrokeStatus.Correct, 0), character));
    }

    [Fact]
    public void Too_many_strokes_says_how_many_the_character_has()
    {
        var character = Character(Line((20, 30), (90, 30)), Line((55, 10), (55, 100)));
        var result = new CharacterGradeResult(
            [Result(0, StrokeStatus.Correct, 0), Result(1, StrokeStatus.Correct, 1),
             new StrokeResult(2, StrokeStatus.ShapeMismatch, null, null, null)],
            ExpectedStrokeCount: 2,
            VariantId: null);

        var messages = StrokeFeedback.Describe(result, character);

        Assert.Equal(["Huruf ini hanya punya 2 goresan."], messages);
    }

    [Fact]
    public void Too_few_strokes_says_how_many_are_still_missing()
    {
        var character = Character(Line((0, 0), (1, 0)), Line((0, 2), (1, 2)), Line((0, 4), (1, 4)));
        var result = new CharacterGradeResult(
            [Result(0, StrokeStatus.Correct, 0), Result(1, StrokeStatus.Correct, 1)],
            ExpectedStrokeCount: 3,
            VariantId: null);

        var messages = StrokeFeedback.Describe(result, character);

        Assert.Equal(["Huruf ini punya 3 goresan, baru 2 yang ditulis."], messages);
    }

    [Fact]
    public void Character_messages_list_each_wrong_stroke_in_order()
    {
        var character = Character(Line((20, 30), (90, 30)), Line((55, 10), (55, 100)));
        var result = new CharacterGradeResult(
            [Result(0, StrokeStatus.ShapeMismatch, 0, MismatchReason.StartPosition),
             Result(1, StrokeStatus.ReversedDirection, 1)],
            ExpectedStrokeCount: 2,
            VariantId: null);

        var messages = StrokeFeedback.Describe(result, character);

        Assert.Equal(
            ["Goresan ke-1 dimulai terlalu jauh dari titik awalnya.",
             "Goresan ke-2 seharusnya ditulis dari atas ke bawah."],
            messages);
    }

    [Fact]
    public void Passed_character_has_no_messages()
    {
        var character = Character(Line((20, 30), (90, 30)));
        var result = new CharacterGradeResult([Result(0, StrokeStatus.Correct, 0)], 1, null);

        Assert.Empty(StrokeFeedback.Describe(result, character));
    }
}
