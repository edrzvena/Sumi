using System.Text.Json;
using Sumi.Core.Options;

namespace Sumi.Tests.Helpers;

/// <summary>Reads the real settings from the web app's appsettings.json.</summary>
public static class AppSettings
{
    public static StrokeGradingOptions StrokeGrading() => Read<StrokeGradingOptions>(StrokeGradingOptions.SectionName);

    public static ReviewOptions Reviews() => Read<ReviewOptions>(ReviewOptions.SectionName);

    private static T Read<T>(string section)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        return document.RootElement.GetProperty(section).Deserialize<T>(JsonSerializerOptions.Web)!;
    }
}
