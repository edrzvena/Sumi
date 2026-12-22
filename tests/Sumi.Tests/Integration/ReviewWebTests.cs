using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sumi.Tests.Integration;

public class ReviewWebTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object Result(object? memory = null, string item = "あ") => new[]
    {
        new { item, kind = "write", memory, passed = true, hadMistake = false, seconds = 30 },
    };

    [Fact]
    public async Task Memory_returned_by_one_review_feeds_the_next()
    {
        var first = await PostAsync(Result());
        var second = await PostAsync(Result(first.GetProperty("memory")));

        Assert.True(second.GetProperty("memory").GetProperty("stability").GetDouble()
            >= first.GetProperty("memory").GetProperty("stability").GetDouble());
        Assert.True(second.TryGetProperty("dueAt", out _));
    }

    [Fact]
    public async Task Impossible_memory_or_unknown_item_is_a_bad_request()
    {
        var impossible = new { stability = -1, difficulty = 50, reviewedAt = DateTimeOffset.UtcNow };

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/reviews", Result(impossible))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/reviews", Result(item: "?"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/reviews", Array.Empty<object>())).StatusCode);
    }

    [Fact]
    public async Task Cards_and_page_are_served()
    {
        var cards = await _client.GetFromJsonAsync<JsonElement>("/api/reviews/cards?items=あ&items=きゃ&words=今日");

        Assert.Equal(3, cards.GetProperty("cards").GetArrayLength());
        Assert.Contains("kya", cards.GetProperty("readings").EnumerateArray().Select(r => r.GetProperty("sound").GetString()));
        Assert.Contains("data-schedule-url=\"/api/reviews\"", await _client.GetStringAsync("/review"));
    }

    private async Task<JsonElement> PostAsync(object results)
    {
        var response = await _client.PostAsJsonAsync("/api/reviews", results);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>())[0];
    }
}
