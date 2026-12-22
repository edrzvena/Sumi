using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Data.Samples;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Integration;

/// <summary>Grades real handwriting with the configured thresholds, so changing either one shows its effect.</summary>
public class SampleGradingTests
{
    private static readonly string FixturePath =
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "Samples", "hiragana.jsonl");

    [RequiresSamplesFact]
    public void Every_collected_sample_gets_its_expected_verdict()
    {
        using var stream = File.OpenRead(FixturePath);
        var samples = SampleFile.Read(stream);
        var evaluator = new GradingEvaluator(new SeedCharacterRepository(), new StrokeGrader(AppSettings.StrokeGrading()));

        var misjudged = samples
            .Where(s => evaluator.Evaluate([s], Strictness.Normal).Counts.Keys.Any(c => c.Expected != c.Actual))
            .Select(s => $"sample {s.Id}: {s.Char} by {s.Writer}, {s.Expected}")
            .ToList();

        Assert.NotEmpty(samples);
        Assert.True(misjudged.Count == 0,
            $"{misjudged.Count} of {samples.Count} samples were misjudged:\n{string.Join('\n', misjudged)}");
    }

    /// <summary>Reports the test as skipped, not passed, while no handwriting has been exported.</summary>
    private sealed class RequiresSamplesFactAttribute : FactAttribute
    {
        public RequiresSamplesFactAttribute()
        {
            if (!File.Exists(FixturePath))
                Skip = "No handwriting exported yet; run the export command of tools/Sumi.DataPipeline.";
        }
    }
}
