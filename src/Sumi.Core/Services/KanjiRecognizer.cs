using Sumi.Core.Entities;
using Sumi.Core.Helpers;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Core.Services;

/// <summary>
/// Finds characters that look like a drawing. Unlike <see cref="StrokeGrader"/> it ignores stroke order and
/// direction, because people search for characters they cannot write yet. Register as a singleton.
/// </summary>
public sealed class KanjiRecognizer(ICharacterRepository characters)
{
    private const int PointsPerStroke = 8;
    private const int StrokeCountTolerance = 2;

    /// <summary>How many characters survive the quick look at where strokes are.</summary>
    private const int Shortlist = 250;

    /// <summary>Cost of a missing or extra stroke, as a share of the size of the character.</summary>
    private const double UnmatchedCost = 0.35;

    private readonly Lazy<ILookup<int, Shape>> _shapes = new(() => characters.GetAll()
        .Select(c => new Shape(c.Char, Normalize(c.Strokes)))
        .ToLookup(s => s.Strokes.Length));

    /// <returns>The most similar characters first.</returns>
    public IReadOnlyList<string> Recognize(IReadOnlyList<IReadOnlyList<StrokePoint>> strokes, int count)
    {
        if (strokes.Count == 0)
            return [];

        var drawing = Normalize(strokes);
        return Enumerable.Range(strokes.Count - StrokeCountTolerance, StrokeCountTolerance * 2 + 1)
            .SelectMany(n => _shapes.Value[n])
            .OrderBy(s => RoughDifference(drawing, s.Strokes))
            .Take(Shortlist)
            .Select(s => (s.Char, Difference: Difference(drawing, s.Strokes)))
            .OrderBy(s => s.Difference)
            .Take(count)
            .Select(s => s.Char)
            .ToList();
    }

    /// <summary>Compares only the middles of strokes, which is enough to rule most characters out.</summary>
    private static double RoughDifference(StrokePoint[][] a, StrokePoint[][] b) =>
        (NearestMiddles(a, b) + NearestMiddles(b, a) + Math.Abs(a.Length - b.Length) * UnmatchedCost) / Math.Max(a.Length, b.Length);

    private static double NearestMiddles(StrokePoint[][] from, StrokePoint[][] to)
    {
        var total = 0d;
        foreach (var stroke in from)
        {
            var nearest = double.MaxValue;
            foreach (var other in to)
                nearest = Math.Min(nearest, StrokeGeometry.Distance(stroke[PointsPerStroke / 2], other[PointsPerStroke / 2]));
            total += nearest;
        }
        return total;
    }

    /// <summary>Pairs up the closest strokes and averages how far apart they are.</summary>
    private static double Difference(StrokePoint[][] a, StrokePoint[][] b)
    {
        var pairs = new List<(double Cost, int A, int B)>(a.Length * b.Length);
        for (var i = 0; i < a.Length; i++)
        {
            for (var j = 0; j < b.Length; j++)
                pairs.Add((StrokeDifference(a[i], b[j]), i, j));
        }
        pairs.Sort((x, y) => x.Cost.CompareTo(y.Cost));

        var isUsedA = new bool[a.Length];
        var isUsedB = new bool[b.Length];
        var total = Math.Abs(a.Length - b.Length) * UnmatchedCost;
        foreach (var (cost, i, j) in pairs)
        {
            if (isUsedA[i] || isUsedB[j])
                continue;
            isUsedA[i] = isUsedB[j] = true;
            total += cost;
        }
        return total / Math.Max(a.Length, b.Length);
    }

    private static double StrokeDifference(StrokePoint[] a, StrokePoint[] b)
    {
        double same = 0, reversed = 0;
        for (var i = 0; i < PointsPerStroke; i++)
        {
            same += StrokeGeometry.Distance(a[i], b[i]);
            reversed += StrokeGeometry.Distance(a[i], b[PointsPerStroke - 1 - i]);
        }
        return Math.Min(same, reversed) / PointsPerStroke;
    }

    /// <summary>Centres the character and scales it to size 1, so place and size on the board do not matter.</summary>
    private static StrokePoint[][] Normalize(IReadOnlyList<IReadOnlyList<StrokePoint>> strokes)
    {
        var points = strokes.SelectMany(s => s).ToList();
        var (left, right) = (points.Min(p => p.X), points.Max(p => p.X));
        var (top, bottom) = (points.Min(p => p.Y), points.Max(p => p.Y));
        var size = Math.Max(Math.Max(right - left, bottom - top), 1);
        return strokes
            .Select(s => StrokeGeometry.Resample(s, PointsPerStroke)
                .Select(p => new StrokePoint((p.X - (left + right) / 2) / size, (p.Y - (top + bottom) / 2) / size))
                .ToArray())
            .ToArray();
    }

    private sealed record Shape(string Char, StrokePoint[][] Strokes);
}
