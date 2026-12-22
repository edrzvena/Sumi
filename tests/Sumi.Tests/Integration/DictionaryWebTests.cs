using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Tests.Integration;

public class DictionaryWebTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/kanji", "Cari kanji")]
    [InlineData("/kanji/水", "Tambah ke latihanku")]
    [InlineData("/kanji/人", "Dibaca sebagai satu kesatuan")]
    [InlineData("/kanji/森/write", "id=\"lesson-data\"")]
    [InlineData("/", "href=\"/kanji\"")]
    public async Task Pages_open(string url, string content)
    {
        Assert.Contains(content, WebUtility.HtmlDecode(await _client.GetStringAsync(url)));
    }

    [Theory]
    [InlineData("/kanji/x")]
    [InlineData("/kanji/あ/write")]
    public async Task Unknown_kanji_is_not_found(string url)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Search_by_text_parts_and_drawing_find_kanji()
    {
        var text = await _client.GetFromJsonAsync<JsonElement>("/api/dictionary/search?text=air");
        var parts = await _client.GetFromJsonAsync<JsonElement>("/api/dictionary/parts?parts=化&parts=木");
        var strokes = new SeedCharacterRepository().Find("休")!.Strokes.Select(s => s.Select(p => new { x = p.X, y = p.Y }));
        var response = await _client.PostAsJsonAsync("/api/dictionary/recognize", new { strokes });
        var drawing = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains("水", Chars(text.GetProperty("kanji")));
        Assert.Contains("休", Chars(parts.GetProperty("kanji")));
        Assert.Equal("休", Chars(drawing)[0]);
    }

    [Fact]
    public async Task Bad_input_is_refused()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/api/dictionary/search")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/api/dictionary/search?text=" + new string('a', 101))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/dictionary/recognize", new { strokes = new object[] { Array.Empty<object>() } })).StatusCode);
    }

    private static List<string?> Chars(JsonElement kanji) => kanji.EnumerateArray().Select(k => k.GetProperty("char").GetString()).ToList();
}
