using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Tests.Unit.Services;

public class KanjiRecognizerTests
{
    private static readonly SeedCharacterRepository Characters = new();
    private static readonly KanjiRecognizer Recognizer = new(Characters);

    [Theory]
    [InlineData("休")]
    [InlineData("水")]
    [InlineData("語")]
    [InlineData("一")]
    [InlineData("き")]
    public void Finds_a_character_first_whatever_the_order_direction_size_and_place(string character)
    {
        var strokes = Characters.Find(character)!.Strokes
            .Reverse()
            .Select(s => (IReadOnlyList<StrokePoint>)s.Reverse().Select(p => new StrokePoint(p.X * 0.4 + 50, p.Y * 0.4 + 10)).ToList())
            .ToList();

        Assert.Equal(character, Recognizer.Recognize(strokes, 10)[0]);
    }

    [Fact]
    public void Shaky_writing_is_still_found_among_ten_candidates()
    {
        var random = new Random(1);
        var tried = Characters.GetAll().Where(c => c.Script == Script.Kanji && c.StrokeCount > 3).Where((_, i) => i % 25 == 0).ToList();

        var found = tried.Count(c => Recognizer.Recognize(Shake(c, random), 10).Contains(c.Char));

        Assert.True(found >= tried.Count * 0.9, $"Found {found} of {tried.Count}");
    }

    [Fact]
    public void Nothing_drawn_gives_nothing()
    {
        Assert.Empty(Recognizer.Recognize([], 10));
    }

    /// <summary>Moves and resizes every stroke a little, as an unpractised hand would, in a random order.</summary>
    private static List<IReadOnlyList<StrokePoint>> Shake(Character character, Random random)
    {
        var strokes = character.Strokes.ToArray();
        random.Shuffle(strokes);
        return strokes.Select(stroke =>
        {
            double Offset() => (random.NextDouble() - 0.5) * 12;
            var (dx, dy, scale) = (Offset(), Offset(), 0.85 + random.NextDouble() * 0.3);
            var center = stroke[stroke.Count / 2];
            return (IReadOnlyList<StrokePoint>)stroke
                .Select(p => new StrokePoint(center.X + (p.X - center.X) * scale + dx, center.Y + (p.Y - center.Y) * scale + dy))
                .ToList();
        }).ToList();
    }
}
