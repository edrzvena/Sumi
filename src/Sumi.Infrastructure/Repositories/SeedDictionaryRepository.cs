using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Keeps the whole dictionary in memory. Register as a singleton.</summary>
public sealed class SeedDictionaryRepository : IDictionaryRepository
{
    private readonly DictionaryFile.Contents _contents = SeedData.Dictionary();
    private readonly Dictionary<string, DictionaryKanji> _kanji;
    private readonly ILookup<string, DictionaryWord> _words;

    public SeedDictionaryRepository()
    {
        _kanji = _contents.Kanji.ToDictionary(k => k.Char);
        _words = _contents.Words
            .SelectMany(w => w.Written.EnumerateRunes().Select(r => r.ToString()).Distinct(), (w, c) => (Char: c, Word: w))
            .ToLookup(p => p.Char, p => p.Word);
    }

    public IReadOnlyList<DictionaryKanji> Kanji => _contents.Kanji;

    public IReadOnlyList<DictionaryWord> Words => _contents.Words;

    public IReadOnlyList<KanjiPart> Parts => _contents.Parts;

    public DictionaryKanji? FindKanji(string character) => _kanji.GetValueOrDefault(character);

    public IReadOnlyList<DictionaryWord> WordsWith(string character) => _words[character].ToList();
}
