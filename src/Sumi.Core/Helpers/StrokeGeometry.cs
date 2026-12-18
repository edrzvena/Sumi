using Sumi.Core.Entities;

namespace Sumi.Core.Helpers;

public static class StrokeGeometry
{
    public static double Distance(StrokePoint a, StrokePoint b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    public static double Length(IReadOnlyList<StrokePoint> points)
    {
        var length = 0d;
        for (var i = 1; i < points.Count; i++)
            length += Distance(points[i - 1], points[i]);
        return length;
    }

    /// <summary>
    /// Returns <paramref name="count"/> points spaced evenly along the path, so strokes drawn
    /// fast (few points) and slow (many points) can be compared point by point.
    /// </summary>
    public static IReadOnlyList<StrokePoint> Resample(IReadOnlyList<StrokePoint> points, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 2);
        ArgumentOutOfRangeException.ThrowIfZero(points.Count);

        var total = Length(points);
        if (total == 0)
            return Enumerable.Repeat(points[0], count).ToArray();

        var result = new StrokePoint[count];
        result[0] = points[0];
        result[count - 1] = points[^1];

        var segment = 1;
        var walkedBeforeSegment = 0d;
        for (var k = 1; k < count - 1; k++)
        {
            var target = total * k / (count - 1);
            var segmentLength = Distance(points[segment - 1], points[segment]);
            while (walkedBeforeSegment + segmentLength < target && segment < points.Count - 1)
            {
                walkedBeforeSegment += segmentLength;
                segment++;
                segmentLength = Distance(points[segment - 1], points[segment]);
            }

            var t = segmentLength == 0 ? 0 : (target - walkedBeforeSegment) / segmentLength;
            var from = points[segment - 1];
            var to = points[segment];
            result[k] = new StrokePoint(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
        }

        return result;
    }
}
