using Sumi.Core.Entities;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.Tests.Unit.Providers;

public class SvgPathFlattenerTests
{
    private static StrokePoint P(double x, double y) => new(x, y);

    private static void AssertPoints(StrokePoint[] expected, IReadOnlyList<StrokePoint> actual)
    {
        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].X, actual[i].X, precision: 6);
            Assert.Equal(expected[i].Y, actual[i].Y, precision: 6);
        }
    }

    [Fact]
    public void Cubic_curve_is_sampled_between_its_end_points()
    {
        // Control points sit on the line, so the curve's midpoint is (15, 20).
        var points = SvgPathFlattener.Flatten("M10,20c0,0,10,0,10,0", samplesPerCurve: 2);

        AssertPoints([P(10, 20), P(15, 20), P(20, 20)], points);
    }

    [Fact]
    public void Relative_curves_start_where_the_previous_curve_ended()
    {
        var points = SvgPathFlattener.Flatten("M0,0c0,0,0,0,10,0c0,0,0,0,0,10", samplesPerCurve: 1);

        AssertPoints([P(0, 0), P(10, 0), P(10, 10)], points);
    }

    [Fact]
    public void Absolute_curve_uses_coordinates_as_given()
    {
        var points = SvgPathFlattener.Flatten("M3,3C0,0,0,0,5,5", samplesPerCurve: 1);

        AssertPoints([P(3, 3), P(5, 5)], points);
    }

    [Fact]
    public void Compact_numbers_without_separators_are_split_correctly()
    {
        // ".5.5" is 0.5 then 0.5; "2.0-3" is 2.0 then -3.
        var points = SvgPathFlattener.Flatten("M1.5-2c.5.5,1-1,2.0-3", samplesPerCurve: 1);

        AssertPoints([P(1.5, -2), P(3.5, -5)], points);
    }

    [Fact]
    public void Repeated_parameters_continue_the_same_command()
    {
        var points = SvgPathFlattener.Flatten("M0,0c0,0,0,0,1,0,0,0,0,0,1,0", samplesPerCurve: 1);

        AssertPoints([P(0, 0), P(1, 0), P(2, 0)], points);
    }

    [Fact]
    public void Smooth_curve_reflects_the_previous_control_point()
    {
        // First control of the "s" segment is (15,-10), mirrored from (5,10) around (10,0).
        // With that reflection the midpoint lands exactly on (20, 0).
        var points = SvgPathFlattener.Flatten("M0,0C0,0,5,10,10,0s15,10,20,0", samplesPerCurve: 2);

        Assert.Equal(20, points[3].X, precision: 6);
        Assert.Equal(0, points[3].Y, precision: 6);
    }

    [Fact]
    public void Line_commands_add_their_end_points()
    {
        var points = SvgPathFlattener.Flatten("M0,0L10,0l0,10");

        AssertPoints([P(0, 0), P(10, 0), P(10, 10)], points);
    }

    [Fact]
    public void Unsupported_command_is_rejected()
    {
        Assert.Throws<FormatException>(() => SvgPathFlattener.Flatten("M0,0A5,5,0,0,1,10,10"));
    }
}
