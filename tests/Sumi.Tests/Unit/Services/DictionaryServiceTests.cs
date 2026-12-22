using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Tests.Unit.Services;

public class DictionaryServiceTests
{
    private static readonly SeedCharacterRepository Characters = new();
    private static readonly DictionaryService Service =
        new(new SeedDictionaryRepository(), Characters, new SeedLessonRepository(), new KanjiRecognizer(Characters));

    [Fact]
    public void Readings_are_shown_through_words_and_exceptions_are_kept_apart()
    {
        var person = Service.GetKanji("人")!;

        Assert.Equal("orang", person.Meaning);
        Assert.True(person.IsTranslated);
        Assert.Equal(["ジン", "ニン", "ひと"], person.Readings.Select(r => r.Reading).Take(3));
        Assert.Equal("jin", person.Readings[0].Latin);
        Assert.Contains("人", person.Readings.Single(r => r.Reading == "ひと").Words.Select(w => w.Written));
        Assert.Contains("大人", person.WholeWords.Select(w => w.Written));
        Assert.All(person.Readings, r => Assert.InRange(r.Words.Count, 0, 4));
    }

    [Fact]
    public void Long_vowels_in_chinese_readings_are_written_with_a_macron()
    {
        Assert.Contains("kō", Service.GetKanji("高")!.Readings.Select(r => r.Latin));
    }

    [Fact]
    public void Missing_translation_falls_back_to_English()
    {
        var untranslated = new SeedDictionaryRepository().Kanji.First(k => k.Meaning is null && k.MeaningsEn.Count > 0);
        var page = Service.GetKanji(untranslated.Char)!;

        Assert.False(page.IsTranslated);
        Assert.StartsWith(untranslated.MeaningsEn[0], page.Meaning);
    }

    [Theory]
    [InlineData("air", null, "水")]
    [InlineData("mizu", "みず", "水")]
    [InlineData("water", null, "水")]
    [InlineData("ミズ", "ミズ", "水")]
    [InlineData("gunung", null, "山")]
    [InlineData("水", null, "水")]
    public void Finds_kanji_by_meaning_reading_or_the_kanji_itself(string text, string? reading, string expected)
    {
        Assert.Contains(expected, Service.Search(text, reading).Kanji.Take(3).Select(k => k.Char));
    }

    [Fact]
    public void Finds_words_by_writing_and_reading()
    {
        Assert.Equal("学校", Service.Search("学校", null).Words[0].Written);
        Assert.Contains("学校", Service.Search("gakkou", "がっこう").Words.Select(w => w.Written));
        Assert.Empty(Service.Search("zzzz", null).Words);
    }

    [Fact]
    public void Kanji_must_contain_every_chosen_part_and_dead_ends_are_ruled_out()
    {
        var result = Service.FindByParts(["化", "木"]);

        Assert.Contains("休", result.Kanji.Select(k => k.Char));
        Assert.DoesNotContain("林", result.Kanji.Select(k => k.Char));
        Assert.Contains("木", result.PossibleParts);
        Assert.True(result.PossibleParts.Count < Service.Parts.Count);
        Assert.Equal(result.Kanji.Select(k => k.StrokeCount).Order(), result.Kanji.Select(k => k.StrokeCount));
    }

    [Fact]
    public void Stand_in_symbols_are_shown_as_the_real_part()
    {
        Assert.Contains(("化", "亻"), Service.GetKanji("休")!.Parts.Select(p => (p.Key, p.Display)));
    }

    [Fact]
    public void Any_kanji_with_stroke_data_can_be_practised()
    {
        var lesson = Service.GetPractice("森")!;

        Assert.Empty(lesson.Quiz);
        Assert.Equal(12, Assert.Single(lesson.Letters).Strokes.Count);
        Assert.Null(Service.GetPractice("あ"));
    }
}
