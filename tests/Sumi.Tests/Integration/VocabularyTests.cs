using System.Net;
using System.Text.RegularExpressions;
using Sumi.Core.Entities;
using Sumi.Core.Helpers;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Tests.Integration;

public partial class VocabularyTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    private static readonly SeedVocabularyRepository Vocabulary = new();
    private static readonly IReadOnlyList<VocabularyLesson> Lessons = Vocabulary.GetAll();
    private static readonly IReadOnlyList<Sentence> Sentences =
        Lessons.SelectMany(l => l.Words).Select(w => w.Example).OfType<Sentence>().DistinctBy(s => s.Id).ToList();
    private readonly HttpClient _client = factory.CreateClient();

    private static string Read(IEnumerable<FuriganaPart> parts) => string.Concat(parts.Select(f => f.Ruby ?? f.Text));

    [Fact]
    public void Every_word_is_taught_once_from_the_easiest_level_to_the_hardest()
    {
        var ids = Lessons.SelectMany(l => l.Words).Select(w => w.Word.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal([5, 4, 3, 2, 1], Lessons.Select(l => l.Level).Distinct());
        Assert.Equal(Lessons.Count, Lessons.Select(l => l.Slug).Distinct().Count());
        Assert.All(Lessons, l => Assert.InRange(l.Words.Count, 4, 8));
        Assert.True(Lessons.Where(l => l.Level == 5).Sum(l => l.Words.Count) > 600);
    }

    [Fact]
    public void Beginner_words_are_grouped_by_topic_and_all_in_Indonesian()
    {
        var beginner = Lessons.Where(l => l.Level >= 4).ToList();

        Assert.Equal(["Sapaan", "Perkenalan"], beginner.Select(l => l.Topic).Distinct().Take(2));
        Assert.All(beginner.SelectMany(l => l.Words), w => Assert.False(string.IsNullOrWhiteSpace(w.Word.Meaning)));
        Assert.All(Lessons.SelectMany(l => l.Words), w => Assert.True(w.Word.Meaning is not null || w.Word.MeaningsEn.Count > 0));
    }

    [Fact]
    public void Furigana_spells_out_every_word()
    {
        Assert.All(Lessons.SelectMany(l => l.Words).Select(w => w.Word), w =>
        {
            Assert.Equal(w.Written, string.Concat(w.Furigana.Select(f => f.Text)));
            Assert.Equal(Kana.ToHiragana(w.Reading), Kana.ToHiragana(Read(w.Furigana)));
        });
    }

    [Fact]
    public void Sentences_have_a_translation_and_hiragana_above_all_kanji()
    {
        Assert.True(Sentences.Count > 300);
        Assert.All(Sentences, s =>
        {
            Assert.NotEmpty(s.Meaning);
            Assert.All(s.Furigana, f => Assert.Equal(KanjiPattern().IsMatch(f.Text), f.Ruby is not null));
            Assert.DoesNotMatch(KanjiPattern(), Read(s.Furigana));
        });
    }

    [Theory]
    [InlineData("大勢", "おおぜい")]
    [InlineData("日本", "にほん")]
    [InlineData("角", "かど")]
    [InlineData("辛", "から")]
    [InlineData("弾", "ひ")]
    public void Sentences_use_the_reading_that_fits(string written, string reading)
    {
        // Furigana may be split per kanji, so what stands above the whole text is compared.
        var found = Sentences
            .SelectMany(s => Enumerable.Range(0, s.Furigana.Count).SelectMany(i => new[] { 1, 2 }.Select(n => s.Furigana.Skip(i).Take(n).ToList())))
            .Where(p => string.Concat(p.Select(f => f.Text)) == written)
            .Select(Read)
            .Distinct()
            .ToList();

        Assert.Equal([reading], found);
    }

    [Fact]
    public void What_is_read_nan_before_desu_and_nani_elsewhere()
    {
        var what = Sentences
            .SelectMany(s => s.Furigana.Zip(s.Furigana.Skip(1)))
            .Where(p => p.First.Text == "何")
            .ToList();

        Assert.NotEmpty(what);
        Assert.All(what, p => Assert.Equal(p.Second.Text.StartsWith("で") ? "なん" : "なに", p.First.Ruby));
    }

    [Fact]
    public void Lesson_links_to_the_next_one_and_offers_choices_from_nearby()
    {
        var service = new VocabularyService(Vocabulary);
        var first = service.Get(Lessons[0].Slug)!;

        Assert.Equal(Lessons[1].Slug, first.NextSlug);
        Assert.Null(service.Get(Lessons[^1].Slug)!.NextSlug);
        Assert.Null(service.Get("missing"));
        Assert.Contains(first.Words, w => w.Example is not null);
        Assert.True(first.Known.Count(r => r.Kind == Core.Enums.ReadingKind.Sentence) >= 4);
        Assert.InRange(first.Known.Count, 8, 150);
    }

    [Fact]
    public async Task Words_and_kanji_are_shown_for_one_level_at_a_time()
    {
        var n5 = await _client.GetStringAsync("/lessons");
        var n4 = WebUtility.HtmlDecode(await _client.GetStringAsync("/lessons?level=n4"));

        Assert.Contains("Perkenalan", n5);
        Assert.DoesNotContain("Perkenalan", n4);
        Assert.Contains("Sakit dan sembuh", n4);
        Assert.Contains("data-letter=\"体\"", WebUtility.HtmlDecode(await _client.GetStringAsync("/lessons?level=n4")));
        Assert.Contains("perkiraan", n4);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/lessons?level=n9")).StatusCode);
    }

    [Fact]
    public async Task Word_lesson_opens_and_an_unknown_one_is_not_found()
    {
        Assert.Contains("Sapaan", await _client.GetStringAsync($"/words/{Lessons[0].Slug}"));
        Assert.Contains("belum diterjemahkan", await _client.GetStringAsync($"/words/{Lessons.First(l => l.Level == 1).Slug}"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/words/missing")).StatusCode);
    }

    [GeneratedRegex(@"[\u4e00-\u9fff々]")]
    private static partial Regex KanjiPattern();
}
