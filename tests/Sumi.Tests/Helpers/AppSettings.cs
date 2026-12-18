using System.Text.Json;
using Sumi.Core.Options;

namespace Sumi.Tests.Helpers;

/// <summary>Reads the real grading thresholds from the web app's appsettings.json.</summary>
public static class AppSettings
{
    public static StrokeGradingOptions StrokeGrading()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        return document.RootElement.GetProperty(StrokeGradingOptions.SectionName)
            .Deserialize<StrokeGradingOptions>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
