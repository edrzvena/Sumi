using System.Text;
using Sumi.Core.Enums;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.Tests.Unit.Providers;

public class KanjiVgReaderTests
{
    private static Stream Fixture(string name) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "KanjiVg", name));

    private static Stream Svg(string body) => new MemoryStream(Encoding.UTF8.GetBytes(
        $"""<svg xmlns="http://www.w3.org/2000/svg" xmlns:kvg="http://kanjivg.tagaini.net" viewBox="0 0 109 109">{body}</svg>"""));

    [Fact]
    public void Reads_character_identity_from_the_file()
    {
        using var file = Fixture("03042.svg");

        var character = KanjiVgReader.Read(file);

        Assert.Equal("あ", character.Char);
        Assert.Equal("03042", character.Codepoint);
        Assert.Equal(Script.Hiragana, character.Script);
    }

    [Fact]
    public void Reads_strokes_in_writing_order_with_their_real_start_and_end()
    {
        using var file = Fixture("03042.svg");

        var strokes = KanjiVgReader.Read(file).Strokes;

        Assert.Equal(3, strokes.Count);
        // Stroke 1: "M31.01,33 c… 5.25,1.75 c… 29.5,-4.25 c… 6.62,-0.5" ends at (72.38, 30).
        Assert.Equal(31.01, strokes[0][0].X, precision: 2);
        Assert.Equal(33, strokes[0][0].Y, precision: 2);
        Assert.Equal(72.38, strokes[0][^1].X, precision: 2);
        Assert.Equal(30, strokes[0][^1].Y, precision: 2);
        // Stroke 2 starts at its own M command.
        Assert.Equal(49.76, strokes[1][0].X, precision: 2);
        Assert.Equal(17.62, strokes[1][0].Y, precision: 2);
    }

    [Fact]
    public void Rejects_a_file_whose_stroke_numbers_do_not_match_its_paths()
    {
        using var svg = Svg("""
            <g id="kvg:StrokePaths_03044"><g id="kvg:03044">
              <path id="kvg:03044-s1" d="M10,10c0,0,0,0,10,0"/>
              <path id="kvg:03044-s2" d="M10,20c0,0,0,0,10,0"/>
            </g></g>
            <g id="kvg:StrokeNumbers_03044"><text>1</text></g>
            """);

        Assert.Throws<InvalidDataException>(() => KanjiVgReader.Read(svg));
    }

    [Fact]
    public void Orders_strokes_by_their_stroke_number_not_by_file_position()
    {
        using var svg = Svg("""
            <g id="kvg:StrokePaths_03044"><g id="kvg:03044">
              <path id="kvg:03044-s2" d="M50,50c0,0,0,0,10,0"/>
              <path id="kvg:03044-s1" d="M10,10c0,0,0,0,10,0"/>
            </g></g>
            <g id="kvg:StrokeNumbers_03044"><text>1</text><text>2</text></g>
            """);

        var strokes = KanjiVgReader.Read(svg).Strokes;

        Assert.Equal(10, strokes[0][0].X, precision: 6);
        Assert.Equal(50, strokes[1][0].X, precision: 6);
    }
}
