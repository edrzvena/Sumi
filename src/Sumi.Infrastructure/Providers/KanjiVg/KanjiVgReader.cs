using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Providers.KanjiVg;

/// <summary>Reads one KanjiVG SVG file into a <see cref="Character"/> with flattened strokes.</summary>
public static partial class KanjiVgReader
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    public static Character Read(Stream svg)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore };
        using var reader = XmlReader.Create(svg, settings);
        var document = XDocument.Load(reader);

        var strokePaths = document.Descendants(Svg + "g")
            .FirstOrDefault(g => ((string?)g.Attribute("id"))?.StartsWith("kvg:StrokePaths_") == true)
            ?? throw new InvalidDataException("No stroke path group found.");
        var codepoint = ((string)strokePaths.Attribute("id")!)["kvg:StrokePaths_".Length..];

        var strokes = strokePaths.Descendants(Svg + "path")
            .Select(path => (Number: StrokeNumber((string?)path.Attribute("id")), Data: (string?)path.Attribute("d")))
            .OrderBy(path => path.Number)
            .ToList();

        for (var i = 0; i < strokes.Count; i++)
        {
            if (strokes[i].Number != i + 1)
                throw new InvalidDataException($"{codepoint}: stroke numbers are not 1..{strokes.Count}.");
        }

        var numberLabels = document.Descendants(Svg + "g")
            .Where(g => ((string?)g.Attribute("id"))?.StartsWith("kvg:StrokeNumbers_") == true)
            .SelectMany(g => g.Elements(Svg + "text"))
            .Count();
        if (numberLabels != strokes.Count)
            throw new InvalidDataException(
                $"{codepoint}: {strokes.Count} stroke paths but {numberLabels} stroke number labels.");

        var scalar = int.Parse(codepoint, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Character
        {
            Char = char.ConvertFromUtf32(scalar),
            Codepoint = codepoint,
            Script = ScriptOf(scalar),
            Strokes = strokes
                .Select(s => SvgPathFlattener.Flatten(s.Data ?? throw new InvalidDataException($"{codepoint}: path without data.")))
                .ToList(),
        };
    }

    private static int StrokeNumber(string? id)
    {
        var match = id is null ? null : StrokeIdPattern().Match(id);
        if (match is not { Success: true })
            throw new InvalidDataException($"Unexpected stroke path id '{id}'.");
        return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static Script ScriptOf(int scalar) => scalar switch
    {
        >= 0x3040 and <= 0x309F => Script.Hiragana,
        >= 0x30A0 and <= 0x30FF => Script.Katakana,
        _ => Script.Kanji,
    };

    [GeneratedRegex(@"-s(\d+)$")]
    private static partial Regex StrokeIdPattern();
}
