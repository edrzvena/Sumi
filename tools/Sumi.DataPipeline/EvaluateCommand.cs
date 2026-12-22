using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Services;
using Sumi.Infrastructure;

namespace Sumi.DataPipeline;

/// <summary>Reports how well the configured thresholds judge the collected samples.</summary>
public static class EvaluateCommand
{
    private const int MinWriters = 3;
    private const int MinSamplesPerCategory = 5;

    private static readonly StrokeStatus[] Statuses = Enum.GetValues<StrokeStatus>();

    public static async Task<int> RunAsync()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddUserSecrets(typeof(EvaluateCommand).Assembly)
            .AddEnvironmentVariables()
            .Build();
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(configuration)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        var samples = await scope.ServiceProvider.GetRequiredService<IStrokeSampleRepository>().GetAllAsync();
        if (samples.Count == 0)
        {
            Console.Error.WriteLine("No samples yet. Collect them at /samples first.");
            return 1;
        }

        var writers = samples.Select(s => s.Writer).Distinct().Count();
        Console.WriteLine($"{samples.Count} samples from {writers} writers");
        var thinnest = samples.CountBy(s => (s.Char, s.Expected)).MinBy(c => c.Value);
        if (writers < MinWriters || thinnest.Value < MinSamplesPerCategory)
            Console.WriteLine(
                $"Too few to tune with: aim for {MinWriters} writers and {MinSamplesPerCategory} samples per category "
                + $"(least covered: {thinnest.Key.Char} {thinnest.Key.Expected}, {thinnest.Value}).");

        var evaluator = scope.ServiceProvider.GetRequiredService<GradingEvaluator>();
        foreach (var strictness in Enum.GetValues<Strictness>())
        {
            var report = evaluator.Evaluate(samples, strictness);
            if (strictness == default)
                PrintSpread(report.CorrectScores);
            PrintVerdicts(strictness, report);
        }
        return 0;
    }

    private static void PrintVerdicts(Strictness strictness, GradingReport report)
    {
        Console.WriteLine();
        Console.WriteLine($"{strictness}: expected verdict (rows) and actual verdict (columns), in strokes");
        Console.WriteLine($"{"",-18}{string.Concat(Statuses.Select(s => $"{s,18}"))}{"as expected",14}");
        foreach (var expected in Statuses)
            Console.WriteLine(
                $"{expected,-18}{string.Concat(Statuses.Select(actual => $"{report.Count(expected, actual),18}"))}"
                + $"{report.Accuracy(expected),14:P1}");
    }

    /// <summary>Thresholds below these values would reject that share of correct handwriting.</summary>
    private static void PrintSpread(IReadOnlyList<StrokeScores> scores)
    {
        if (scores.Count == 0)
            return;

        Console.WriteLine();
        Console.WriteLine($"Correct handwriting ({scores.Count} strokes), distance to the reference by percentile");
        Console.WriteLine($"{"",-12}{"5%",9}{"50%",9}{"90%",9}{"95%",9}{"99%",9}");
        Print("ShapeDist", s => s.ShapeDist);
        Print("StartDist", s => s.StartDist);
        Print("EndDist", s => s.EndDist);
        Print("AngleDiff", s => s.AngleDiff);
        Print("LengthRatio", s => s.LengthRatio);

        void Print(string name, Func<StrokeScores, double> measure)
        {
            var sorted = scores.Select(measure).Order().ToList();
            var cells = new[] { 0.05, 0.5, 0.9, 0.95, 0.99 }
                .Select(p => $"{sorted[(int)Math.Ceiling(p * sorted.Count) - 1],9:F2}");
            Console.WriteLine($"{name,-12}{string.Concat(cells)}");
        }
    }
}
