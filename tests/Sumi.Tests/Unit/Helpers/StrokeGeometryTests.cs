using Sumi.Core.Entities;
using Sumi.Core.Helpers;

namespace Sumi.Tests.Unit.Helpers;

public class StrokeGeometryTests
{
    private static StrokePoint P(double x, double y) => new(x, y);

    [Fact]
    public void Length_sums_every_segment_of_the_polyline()
    {
        var length = StrokeGeometry.Length([P(0, 0), P(3, 4), P(3, 10)]);

        Assert.Equal(11, length, precision: 6);
    }

    [Fact]
    public void Resample_spreads_points_evenly_along_a_straight_line()
    {
        var points = StrokeGeometry.Resample([P(0, 0), P(10, 0)], 3);

        Assert.Equal([P(0, 0), P(5, 0), P(10, 0)], points);
    }

    [Fact]
    public void Resample_ignores_how_densely_the_input_was_captured()
    {
        // A fast hand leaves big gaps, a slow hand leaves many points; both must compare equally.
        var points = StrokeGeometry.Resample([P(0, 0), P(1, 0), P(10, 0)], 5);

        Assert.Equal([P(0, 0), P(2.5, 0), P(5, 0), P(7.5, 0), P(10, 0)], points);
    }

    [Fact]
    public void Resample_follows_corners_of_the_path()
    {
        var points = StrokeGeometry.Resample([P(0, 0), P(10, 0), P(10, 10)], 3);

        Assert.Equal([P(0, 0), P(10, 0), P(10, 10)], points);
    }

    [Fact]
    public void Resample_of_a_single_tap_repeats_that_point()
    {
        var points = StrokeGeometry.Resample([P(4, 7)], 3);

        Assert.Equal([P(4, 7), P(4, 7), P(4, 7)], points);
    }

    [Fact]
    public void Resample_rejects_fewer_than_two_target_points()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeGeometry.Resample([P(0, 0), P(1, 1)], 1));
    }
}
