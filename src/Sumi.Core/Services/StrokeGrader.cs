using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Core.Options;

namespace Sumi.Core.Services;

/// <summary>
/// Compares a user's strokes with a character's reference strokes and judges each stroke:
/// correct, reversed, written out of order, or off in shape. Knows nothing about UI.
/// </summary>
public sealed class StrokeGrader(StrokeGradingOptions options)
{
    // Larger than any distance inside the 109 × 109 box, so an unmatched stroke always ranks worst.
    private const double UnmatchedStrokePenalty = 1000;

    public CharacterGradeResult GradeCharacter(
        Character character,
        IReadOnlyList<IReadOnlyList<StrokePoint>> userStrokes,
        Strictness strictness,
        InputDevice device)
    {
        var thresholds = options.For(strictness, device);
        var user = userStrokes.Select(Resample).ToList();

        var forms = new List<(int? VariantId, IReadOnlyList<IReadOnlyList<StrokePoint>> Strokes)>
        {
            (null, character.Strokes),
        };
        forms.AddRange(character.Variants.Select(v => ((int?)v.VariantId, v.Strokes)));

        return forms
            .Select(form => GradeAgainst(form.Strokes.Select(Resample).ToList(), user, thresholds, form.VariantId))
            .OrderByDescending(r => r.Passed)
            .ThenByDescending(r => r.Strokes.Count(s => s.Status == StrokeStatus.Correct))
            .ThenBy(r => r.Strokes.Sum(s => s.Scores?.ShapeDist ?? UnmatchedStrokePenalty))
            .First();
    }

    public StrokeResult GradeNextStroke(
        Character character,
        IReadOnlyList<IReadOnlyList<StrokePoint>> previousStrokes,
        IReadOnlyList<StrokePoint> newStroke,
        Strictness strictness,
        InputDevice device) =>
        GradeCharacter(character, [.. previousStrokes, newStroke], strictness, device).Strokes[^1];

    /// <summary>Measures one stroke against one reference stroke without judging it.</summary>
    public StrokeScores Compare(IReadOnlyList<StrokePoint> userStroke, IReadOnlyList<StrokePoint> referenceStroke) =>
        Measure(Resample(userStroke), Resample(referenceStroke));

    private CharacterGradeResult GradeAgainst(
        IReadOnlyList<IReadOnlyList<StrokePoint>> reference,
        IReadOnlyList<IReadOnlyList<StrokePoint>> user,
        StrokeThresholds thresholds,
        int? variantId)
    {
        var results = new List<StrokeResult>(user.Count);
        var used = new HashSet<int>();

        for (var i = 0; i < user.Count; i++)
        {
            var stroke = user[i];
            StrokeScores? asWritten = null;

            if (i < reference.Count && !used.Contains(i))
            {
                asWritten = Measure(stroke, reference[i]);
                if (Passes(asWritten, thresholds, reference[i]))
                {
                    used.Add(i);
                    results.Add(new StrokeResult(i, StrokeStatus.Correct, i, null, asWritten));
                    continue;
                }

                var reversedReference = reference[i].Reverse().ToList();
                var reversed = Measure(stroke, reversedReference);
                if (Passes(reversed, thresholds, reversedReference)
                    && reversed.ShapeDist < asWritten.ShapeDist * options.ReverseDominanceRatio)
                {
                    used.Add(i);
                    results.Add(new StrokeResult(i, StrokeStatus.ReversedDirection, i, null, reversed));
                    continue;
                }
            }

            var otherMatch = Enumerable.Range(0, reference.Count)
                .Where(j => j != i && !used.Contains(j))
                .Select(j => (Index: j, Scores: Measure(stroke, reference[j])))
                .Where(m => Passes(m.Scores, thresholds, reference[m.Index]))
                .OrderBy(m => m.Scores.ShapeDist)
                .FirstOrDefault();
            if (otherMatch.Scores is not null)
            {
                used.Add(otherMatch.Index);
                results.Add(new StrokeResult(i, StrokeStatus.WrongOrder, otherMatch.Index, null, otherMatch.Scores));
                continue;
            }

            results.Add(asWritten is null
                ? new StrokeResult(i, StrokeStatus.ShapeMismatch, null, null, null)
                : new StrokeResult(i, StrokeStatus.ShapeMismatch, i, MainCause(asWritten, thresholds), asWritten));
        }

        return new CharacterGradeResult(results, reference.Count, variantId);
    }

    private IReadOnlyList<StrokePoint> Resample(IReadOnlyList<StrokePoint> stroke) =>
        StrokeGeometry.Resample(stroke, options.ResamplePoints);

    private bool Passes(StrokeScores scores, StrokeThresholds t, IReadOnlyList<StrokePoint> reference) =>
        scores.ShapeDist <= t.ShapeDist
        && scores.StartDist <= t.StartDist
        && scores.EndDist <= t.EndDist
        && scores.LengthRatio >= t.LengthRatioMin
        && scores.LengthRatio <= t.LengthRatioMax
        && (Chord(reference) < options.AngleMinChordLength || scores.AngleDiff <= t.AngleDiffDeg);

    private static MismatchReason MainCause(StrokeScores scores, StrokeThresholds t)
    {
        if (scores.LengthRatio < t.LengthRatioMin || scores.LengthRatio > t.LengthRatioMax)
            return MismatchReason.Length;
        if (scores.StartDist > t.StartDist)
            return MismatchReason.StartPosition;
        if (scores.EndDist > t.EndDist)
            return MismatchReason.EndPosition;
        return MismatchReason.Shape;
    }

    /// <summary>Both strokes must already be resampled to the same number of points.</summary>
    private static StrokeScores Measure(IReadOnlyList<StrokePoint> user, IReadOnlyList<StrokePoint> reference)
    {
        var shape = 0d;
        for (var k = 0; k < reference.Count; k++)
            shape += StrokeGeometry.Distance(user[k], reference[k]);
        shape /= reference.Count;

        var referenceLength = StrokeGeometry.Length(reference);
        return new StrokeScores(
            ShapeDist: shape,
            StartDist: StrokeGeometry.Distance(user[0], reference[0]),
            EndDist: StrokeGeometry.Distance(user[^1], reference[^1]),
            AngleDiff: AngleBetween(user, reference),
            LengthRatio: referenceLength == 0 ? 1 : StrokeGeometry.Length(user) / referenceLength);
    }

    private static double AngleBetween(IReadOnlyList<StrokePoint> a, IReadOnlyList<StrokePoint> b)
    {
        var angleA = Math.Atan2(a[^1].Y - a[0].Y, a[^1].X - a[0].X);
        var angleB = Math.Atan2(b[^1].Y - b[0].Y, b[^1].X - b[0].X);
        var diff = Math.Abs(angleA - angleB) * 180 / Math.PI;
        return diff > 180 ? 360 - diff : diff;
    }

    private static double Chord(IReadOnlyList<StrokePoint> stroke) => StrokeGeometry.Distance(stroke[0], stroke[^1]);
}
