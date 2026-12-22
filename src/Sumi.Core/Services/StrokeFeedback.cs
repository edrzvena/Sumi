using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Core.Services;

/// <summary>Turns grading results into short, friendly Indonesian messages that name the stroke.</summary>
public static class StrokeFeedback
{
    public static string? Describe(StrokeResult result, Character character) =>
        Describe(result, character.Strokes);

    public static IReadOnlyList<string> Describe(CharacterGradeResult result, Character character)
    {
        var reference = result.VariantId is { } id
            ? character.Variants.First(v => v.VariantId == id).Strokes
            : character.Strokes;

        var messages = result.Strokes
            .Select(stroke => Describe(stroke, reference))
            .OfType<string>()
            .ToList();

        var written = result.Strokes.Count;
        var expected = result.ExpectedStrokeCount;
        if (written > expected)
            messages.Add(TooManyStrokes(expected));
        else if (written < expected)
            messages.Add($"Huruf ini punya {expected} goresan, baru {written} yang ditulis.");

        return messages;
    }

    public static string TooManyStrokes(int expected) => $"Huruf ini hanya punya {expected} goresan.";

    private static string? Describe(StrokeResult result, IReadOnlyList<IReadOnlyList<StrokePoint>> reference)
    {
        var n = result.Index + 1;
        return result.Status switch
        {
            StrokeStatus.Correct => null,
            StrokeStatus.ReversedDirection =>
                $"Goresan ke-{n} seharusnya ditulis {Direction(reference[result.MatchedReference ?? result.Index])}.",
            StrokeStatus.WrongOrder =>
                $"Ini goresan ke-{result.MatchedReference + 1}. Tulis goresan ke-{n} dulu.",
            StrokeStatus.ShapeMismatch when result.MatchedReference is null => null,
            StrokeStatus.ShapeMismatch => result.Reason switch
            {
                MismatchReason.StartPosition => $"Goresan ke-{n} dimulai terlalu jauh dari titik awalnya.",
                MismatchReason.EndPosition => $"Goresan ke-{n} berakhir terlalu jauh dari titik akhirnya.",
                MismatchReason.Length when result.Scores?.LengthRatio < 1 => $"Goresan ke-{n} terlalu pendek.",
                MismatchReason.Length => $"Goresan ke-{n} terlalu panjang.",
                _ => $"Bentuk goresan ke-{n} belum mirip contohnya.",
            },
            _ => throw new ArgumentOutOfRangeException(nameof(result)),
        };
    }

    /// <summary>Describes the start → end direction of a reference stroke (y grows downward).</summary>
    private static string Direction(IReadOnlyList<StrokePoint> stroke)
    {
        var dx = stroke[^1].X - stroke[0].X;
        var dy = stroke[^1].Y - stroke[0].Y;
        var horizontal = Math.Abs(dx);
        var vertical = Math.Abs(dy);

        if (horizontal == 0 && vertical == 0)
            return "ke arah sebaliknya";

        string Side(double d) => d > 0 ? "kiri" : "kanan";
        string OtherSide(double d) => d > 0 ? "kanan" : "kiri";
        string Level(double d) => d > 0 ? "atas" : "bawah";
        string OtherLevel(double d) => d > 0 ? "bawah" : "atas";

        if (vertical >= 2 * horizontal)
            return $"dari {Level(dy)} ke {OtherLevel(dy)}";
        if (horizontal >= 2 * vertical)
            return $"dari {Side(dx)} ke {OtherSide(dx)}";
        return $"dari {Side(dx)} {Level(dy)} ke {OtherSide(dx)} {OtherLevel(dy)}";
    }
}
