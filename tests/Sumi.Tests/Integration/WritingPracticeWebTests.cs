using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Tests.Integration;

public class WritingPracticeWebTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CheckUrl = "/api/writing/check";

    private static readonly object[][] A = SeedData.Hiragana().Single(c => c.Char == "あ").Strokes
        .Select(stroke => stroke.Select(p => (object)new { x = p.X, y = p.Y }).ToArray())
        .ToArray();

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Check(object? previous, object? stroke, string character = "あ", object? strictness = null) =>
        _client.PostAsJsonAsync(CheckUrl, new
        {
            character,
            previousStrokes = previous,
            stroke,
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
    public async Task Writing_page_shows_the_first_character_and_links_to_data_sources()
    {
        var html = await _client.GetStringAsync("/tulis");

        Assert.Contains("<html lang=\"id\">", html);
        Assert.Contains("data-stroke-count=\"3\"", html);
        Assert.Contains("href=\"/sumber-data\"", html);
    }

    [Fact]
    public async Task Data_sources_page_credits_KanjiVG_and_its_license()
    {
        var html = await _client.GetStringAsync("/sumber-data");

        Assert.Contains("KanjiVG", html);
        Assert.Contains("CC BY-SA 3.0", html);
    }
}
