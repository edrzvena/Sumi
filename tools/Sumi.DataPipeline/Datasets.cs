using System.Text.Json;
using Sumi.Core.Entities;

namespace Sumi.DataPipeline;

/// <summary>Opens the unpacked dataset files.</summary>
public static class Datasets
{
    public static async Task<Dictionary<(string, string), IReadOnlyList<FuriganaPart>>> ReadFuriganaAsync(string dir)
    {
        using var file = await OpenAsync(dir, "JmdictFurigana.json");
        return file.RootElement.EnumerateArray().ToDictionary(
            w => (w.GetProperty("text").GetString()!, w.GetProperty("reading").GetString()!),
            w => (IReadOnlyList<FuriganaPart>)w.GetProperty("furigana").EnumerateArray()
                .Select(f => new FuriganaPart(
                    f.GetProperty("ruby").GetString()!, f.TryGetProperty("rt", out var rt) ? rt.GetString() : null))
                .ToList());
    }

    /// <summary>Jonathan Waller's estimated JLPT levels, from https://github.com/davidluzgouveia/kanji-data (MIT).</summary>
    public static async Task<Dictionary<string, int>> ReadKanjiLevelsAsync(string dir)
    {
        using var file = await OpenAsync(Path.Combine(dir, "levels"), "kanji.json");
        return file.RootElement.EnumerateObject()
            .Where(k => k.Value.GetProperty("jlpt_new").ValueKind == JsonValueKind.Number)
            .ToDictionary(k => k.Name, k => k.Value.GetProperty("jlpt_new").GetInt32());
    }

    public static async Task<JsonDocument> OpenAsync(string dir, string pattern)
    {
        // Reading as text drops the byte order mark that JmdictFurigana starts with.
        var path = Directory.GetFiles(dir, pattern).Order().LastOrDefault()
            ?? throw new FileNotFoundException($"No {pattern} in {dir}.");
        return JsonDocument.Parse(await File.ReadAllTextAsync(path));
    }
}
