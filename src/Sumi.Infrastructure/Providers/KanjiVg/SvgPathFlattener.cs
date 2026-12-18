using System.Globalization;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Providers.KanjiVg;

/// <summary>
/// Turns SVG path data (as used by KanjiVG) into a polyline. Supports M, L, C and S commands,
/// absolute and relative, including implicitly repeated parameters.
/// </summary>
public static class SvgPathFlattener
{
    public static IReadOnlyList<StrokePoint> Flatten(string pathData, int samplesPerCurve = 8)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(samplesPerCurve, 1);

        var tokens = new Tokenizer(pathData);
        var points = new List<StrokePoint>();
        var current = new StrokePoint(0, 0);
        StrokePoint? lastControl = null;
        var command = '\0';

        while (tokens.HasMore)
        {
            if (tokens.PeekIsCommand)
                command = tokens.ReadCommand();
            else if (command == '\0')
                throw new FormatException("Path data must start with a command.");

            var relative = char.IsLower(command);
            StrokePoint Read() => Offset(new StrokePoint(tokens.ReadNumber(), tokens.ReadNumber()), relative, current);

            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    current = Read();
                    points.Add(current);
                    lastControl = null;
                    // Extra coordinate pairs after a move are implicit line-tos.
                    command = relative ? 'l' : 'L';
                    break;

                case 'L':
                    current = Read();
                    points.Add(current);
                    lastControl = null;
                    break;

                case 'C':
                {
                    var c1 = Read();
                    var c2 = Read();
                    var end = Read();
                    AddCubic(points, current, c1, c2, end, samplesPerCurve);
                    lastControl = c2;
                    current = end;
                    break;
                }

                case 'S':
                {
                    var c1 = lastControl is { } previous
                        ? new StrokePoint(2 * current.X - previous.X, 2 * current.Y - previous.Y)
                        : current;
                    var c2 = Read();
                    var end = Read();
                    AddCubic(points, current, c1, c2, end, samplesPerCurve);
                    lastControl = c2;
                    current = end;
                    break;
                }

                default:
                    throw new FormatException($"Unsupported path command '{command}'.");
            }
        }

        return points;
    }

    private static StrokePoint Offset(StrokePoint p, bool relative, StrokePoint origin) =>
        relative ? new StrokePoint(origin.X + p.X, origin.Y + p.Y) : p;

    private static void AddCubic(
        List<StrokePoint> points, StrokePoint p0, StrokePoint p1, StrokePoint p2, StrokePoint p3, int samples)
    {
        for (var i = 1; i <= samples; i++)
        {
            var t = (double)i / samples;
            var u = 1 - t;
            var a = u * u * u;
            var b = 3 * u * u * t;
            var c = 3 * u * t * t;
            var d = t * t * t;
            points.Add(new StrokePoint(
                a * p0.X + b * p1.X + c * p2.X + d * p3.X,
                a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y));
        }
    }

    private sealed class Tokenizer(string text)
    {
        private int _position;

        public bool HasMore
        {
            get
            {
                SkipSeparators();
                return _position < text.Length;
            }
        }

        public bool PeekIsCommand
        {
            get
            {
                SkipSeparators();
                return _position < text.Length && char.IsLetter(text[_position]) && text[_position] is not ('e' or 'E');
            }
        }

        public char ReadCommand()
        {
            SkipSeparators();
            return text[_position++];
        }

        public double ReadNumber()
        {
            SkipSeparators();
            var start = _position;
            if (_position < text.Length && text[_position] is '+' or '-')
                _position++;

            var seenDot = false;
            var seenExponent = false;
            while (_position < text.Length)
            {
                var ch = text[_position];
                if (char.IsDigit(ch))
                {
                    _position++;
                }
                else if (ch == '.' && !seenDot && !seenExponent)
                {
                    seenDot = true;
                    _position++;
                }
                else if (ch is 'e' or 'E' && !seenExponent)
                {
                    seenExponent = true;
                    _position++;
                    if (_position < text.Length && text[_position] is '+' or '-')
                        _position++;
                }
                else
                {
                    break;
                }
            }

            if (start == _position)
                throw new FormatException($"Expected a number at position {start} in path data.");

            return double.Parse(text.AsSpan(start, _position - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private void SkipSeparators()
        {
            while (_position < text.Length && (char.IsWhiteSpace(text[_position]) || text[_position] == ','))
                _position++;
        }
    }
}
