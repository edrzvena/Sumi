using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Integration;

public class DictionaryDataTests
{
    private static readonly SeedDictionaryRepository Dictionary = new();
    private static readonly SeedCharacterRepository Characters = new();

    [Fact]
    public void Covers_the_standard_dictionary_and_every_everyday_kanji()
    {
        Assert.True(Dictionary.Kanji.Count > 13_000);
        Assert.Equal(2136, Dictionary.Kanji.Count(k => k.Grade <= 8));
        Assert.All(Dictionary.Kanji.Where(k => k.Grade <= 8), k =>
        {
            Assert.NotNull(Characters.Find(k.Char));
            Assert.False(string.IsNullOrWhiteSpace(k.Meaning));
            Assert.NotEmpty(k.MeaningsEn);
            Assert.NotEmpty(k.Onyomi.Concat(k.Kunyomi));
        });

        // KRADFILE only takes apart the simplified forms of these two.
        Assert.Equal(["剝", "𠮟"], Dictionary.Kanji.Where(k => k.Grade <= 8 && k.Parts.Count == 0).Select(k => k.Char).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Furigana_spells_out_every_word()
    {
        Assert.True(Dictionary.Words.Count > 10_000);
        Assert.All(Dictionary.Words, w =>
        {
            Assert.Equal(w.Written, string.Concat(w.Furigana.Select(f => f.Text)));
            Assert.Equal(Kana.ToHiragana(w.Reading), Kana.ToHiragana(string.Concat(w.Furigana.Select(f => f.Ruby ?? f.Text))));
        });
    }

    [Fact]
    public void Everyday_kanji_pass_the_grader_when_written_like_the_reference()
    {
        var grader = new StrokeGrader(AppSettings.StrokeGrading());

        var failed = Dictionary.Kanji.Where(k => k.Grade <= 8)
            .Select(k => Characters.Find(k.Char)!)
            .Where(c => !grader.GradeCharacter(c, c.Strokes, Strictness.Strict, InputDevice.Touch).Passed)
            .Select(c => c.Char);

        Assert.Empty(failed);
    }
}
