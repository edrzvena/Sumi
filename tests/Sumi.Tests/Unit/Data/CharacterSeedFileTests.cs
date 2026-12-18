using System.Text;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Unit.Data;

public class CharacterSeedFileTests
{
    private static Stream Json(string json) => new MemoryStream(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void Reads_characters_with_strokes_as_point_pairs()
    {
        using var input = Json("""
            {
              "source": "test",
              "characters": [
                {
                  "char": "き", "codepoint": "0304d", "script": "hiragana",
                  "printDiffers": true, "printNote": "catatan",
                  "strokes": [[[10, 20], [30, 40.5]], [[1, 2], [3, 4]]],
                  "variants": [{ "variantId": 1, "note": "varian", "strokes": [[[5, 6], [7, 8]]] }]
                }
              ]
            }
            """);

        var character = Assert.Single(CharacterSeedFile.Read(input));

        Assert.Equal("き", character.Char);
        Assert.Equal("0304d", character.Codepoint);
        Assert.Equal(Script.Hiragana, character.Script);
        Assert.True(character.PrintDiffers);
        Assert.Equal("catatan", character.PrintNote);
        Assert.Equal(2, character.StrokeCount);
        Assert.Equal(new StrokePoint(30, 40.5), character.Strokes[0][1]);
        var variant = Assert.Single(character.Variants);
        Assert.Equal(1, variant.VariantId);
        Assert.Equal("varian", variant.Note);
        Assert.Equal(new StrokePoint(7, 8), variant.Strokes[0][1]);
    }

    [Fact]
    public void Written_file_rounds_coordinates_to_two_decimals_and_reads_back()
    {
        var character = new Character
        {
            Char = "あ",
            Codepoint = "03042",
            Script = Script.Hiragana,
            Strokes = [[new StrokePoint(31.014999, 33), new StrokePoint(72.3849, 30.0001)]],
        };
        using var stream = new MemoryStream();

        CharacterSeedFile.Write(stream, [character], "KanjiVG");
        stream.Position = 0;
        var read = Assert.Single(CharacterSeedFile.Read(stream));

        Assert.Equal([new StrokePoint(31.01, 33), new StrokePoint(72.38, 30)], read.Strokes[0]);
        Assert.Equal("あ", read.Char);
        Assert.False(read.PrintDiffers);
        Assert.Empty(read.Variants);
    }

    [Fact]
    public void Written_file_names_its_data_source()
    {
        using var stream = new MemoryStream();

        CharacterSeedFile.Write(stream, [], "KanjiVG, CC BY-SA 3.0");

        Assert.Contains("\"source\": \"KanjiVG, CC BY-SA 3.0\"", Encoding.UTF8.GetString(stream.ToArray()));
    }
}
