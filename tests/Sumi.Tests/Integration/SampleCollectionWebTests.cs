using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace Sumi.Tests.Integration;

public class SampleCollectionWebTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    private HttpClient Client(bool enabled) => factory
        .WithWebHostBuilder(b => b.UseSetting("SampleCollection:Enabled", enabled.ToString()))
        .CreateClient();

    private static object Sample(object task, string writer = "W1") => new
    {
        writer,
        character = "あ",
        expected = "correct",
        targetStroke = (int?)null,
        strokes = task,
        device = "touch",
    };

    private static readonly object[] ThreeStrokes =
        Enumerable.Range(0, 3).Select(i => (object)new[] { new { x = i, y = 0 }, new { x = i, y = 50 } }).ToArray();

    [Fact]
    public async Task Everything_is_hidden_unless_switched_on()
    {
        var client = Client(enabled: false);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/uji-coba")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/samples?writer=W1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/samples", Sample(ThreeStrokes))).StatusCode);
    }

    [Fact]
    public async Task Writer_saves_a_sample_and_gets_the_next_task()
    {
        var client = Client(enabled: true);
        Assert.Contains("Kode penulis", await client.GetStringAsync("/uji-coba"));

        var response = await client.PostAsJsonAsync("/api/samples", Sample(ThreeStrokes));
        response.EnsureSuccessStatusCode();
        var progress = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, progress.GetProperty("done").GetInt32());
        Assert.Equal("reversedDirection", progress.GetProperty("next").GetProperty("expected").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Budi Santoso")]
    [InlineData("KODEYANGTERLALUPANJANG")]
    public async Task Writer_must_be_a_short_code(string writer)
    {
        var client = Client(enabled: true);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.GetAsync($"/api/samples?writer={Uri.EscapeDataString(writer)}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/samples", Sample(ThreeStrokes, writer))).StatusCode);
    }

    [Fact]
    public async Task Incomplete_character_is_a_bad_request()
    {
        var response = await Client(enabled: true).PostAsJsonAsync("/api/samples", Sample(ThreeStrokes[..2], "W2"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
