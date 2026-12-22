using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Integration;

public class WritingPracticeWebTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private const string CheckUrl = "/api/writing/check";

    private static readonly object[][] A = SeedData.Characters().Single(c => c.Char == "あ").Strokes
        .Select(stroke => stroke.Select(p => (object)new { x = p.X, y = p.Y }).ToArray())
        .ToArray();

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Check(object? previous, object? stroke, string character = "あ", object? strictness = null) =>
        _client.PostAsJsonAsync(CheckUrl, new
        {
            character,
            previousStrokes = previous,
            stroke,
            mode = "guided",
            strictness = strictness ?? "loose",
            device = "touch",
        });

    [Fact]
    public async Task Correct_stroke_is_accepted()
    {
        var response = await Check(Array.Empty<object>(), A[0]);

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("correct", json.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("message").ValueKind);
        Assert.False(json.GetProperty("isComplete").GetBoolean());
    }

    [Fact]
    public async Task Last_stroke_completes_the_character()
    {
        var response = await Check(A[..2], A[2]);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("isComplete").GetBoolean());
    }

    [Fact]
    public async Task Reversed_stroke_is_explained_in_Indonesian()
    {
        var response = await Check(A[..1], A[1].Reverse());

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("reversedDirection", json.GetProperty("status").GetString());
        Assert.Equal("Goresan ke-2 seharusnya ditulis dari atas ke bawah.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Unknown_character_is_not_found()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Check(Array.Empty<object>(), A[0], "x")).StatusCode);
    }

    [Fact]
    public async Task Malformed_strokes_are_a_bad_request()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(Array.Empty<object>(), Array.Empty<object>())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(Array.Empty<object>(), null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(null, A[0])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(new object?[] { null }, A[0])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(new[] { Array.Empty<object>() }, A[0])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(Array.Empty<object>(), Enumerable.Repeat(A[0][0], 5001))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(Array.Empty<object>(), A[0], strictness: "galak")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Check(Array.Empty<object>(), A[0], strictness: 99)).StatusCode);
    }

    [Fact]
    public async Task Whole_character_is_graded_at_once()
    {
        var response = await _client.PostAsJsonAsync("/api/writing/grade",
            new { character = "あ", strokes = A, mode = "manual", strictness = "strict", device = "stylus" });

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("passed").GetBoolean());
        Assert.Equal(3, json.GetProperty("strokes").GetArrayLength());
    }

    [Fact]
    public async Task Mode_must_be_given_so_attempts_are_never_mislabelled()
    {
        var response = await _client.PostAsJsonAsync("/api/writing/grade",
            new { character = "あ", strokes = A, strictness = "loose", device = "touch" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Grading_nothing_is_a_bad_request()
    {
        var response = await _client.PostAsJsonAsync("/api/writing/grade",
            new { character = "あ", strokes = Array.Empty<object>(), mode = "manual", strictness = "loose", device = "touch" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/", "Coba tulis huruf pertamamu")]
    [InlineData("/lessons", "href=\"/lessons/ka#き\"")]
    [InlineData("/lessons/n5-kanji-3", "hari Minggu")]
    [InlineData("/", "Mode tanpa suara")]
    [InlineData("/lessons", "href=\"/intro\"")]
    [InlineData("/lessons", "href=\"/typing\"")]
    [InlineData("/intro", "belum diperiksa")]
    [InlineData("/typing", "Ketik")]
    [InlineData("/lessons", "Kanji")]
    [InlineData("/lessons", "id=\"katakana\"")]
    [InlineData("/lessons/katakana-a", "id=\"lesson-data\"")]
    [InlineData("/lessons/a", "id=\"lesson-data\"")]
    public async Task Pages_are_Indonesian_and_link_to_data_sources(string url, string content)
    {
        var html = WebUtility.HtmlDecode(await _client.GetStringAsync(url));

        Assert.Contains("<html lang=\"id\">", html);
        Assert.Contains(content, html);
        Assert.Contains("href=\"/data-sources\"", html);
    }

    [Fact]
    public async Task Unreviewed_lessons_are_labelled()
    {
        Assert.Contains("belum diperiksa", await _client.GetStringAsync("/lessons"));
        Assert.Contains("belum diperiksa", await _client.GetStringAsync("/lessons/ka"));
    }

    [Fact]
    public async Task Every_lesson_opens_and_unknown_ones_are_not_found()
    {
        foreach (var lesson in SeedData.Lessons())
            Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/lessons/{lesson.Slug}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/lessons/missing")).StatusCode);
    }

    [Fact]
    public async Task Lesson_list_is_one_chart_per_script_without_rows()
    {
        var html = await _client.GetStringAsync("/lessons");

        Assert.DoesNotContain("Baris ", html);
        Assert.Equal(4, html.Split("role=\"tabpanel\"").Length - 1);
        var easiest = SeedData.Lessons().Where(l => l.Level == 5).Sum(l => l.Letters.Count);
        Assert.Equal(75 + 33 + 75 + 33 + easiest, html.Split("class=\"tile\"").Length - 1);
    }

    [Fact]
    public async Task Data_sources_page_credits_every_dataset_and_its_license()
    {
        var html = await _client.GetStringAsync("/data-sources");

        Assert.All(["KANJIDIC2", "JMdict", "JmdictFurigana", "CC BY-SA 4.0", "Jonathan Waller", "TALPCo", "kanji-data", "CC BY 4.0"], name => Assert.Contains(name, html));

        Assert.Contains("KanjiVG", html);
        Assert.Contains("CC BY-SA 3.0", html);
    }
}
