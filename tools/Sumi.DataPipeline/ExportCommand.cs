using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Samples;

namespace Sumi.DataPipeline;

/// <summary>Saves the collected samples to a file the automated tests grade.</summary>
public static class ExportCommand
{
    public static async Task<int> RunAsync(string outputPath)
    {
        await using var services = SampleDatabase.BuildServices();
        await using var scope = services.CreateAsyncScope();
        var samples = await scope.ServiceProvider.GetRequiredService<IStrokeSampleRepository>().GetAllAsync();
        if (samples.Count == 0)
        {
            Console.Error.WriteLine("No samples yet. Collect them at /samples first.");
            return 1;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        await using var file = File.Create(outputPath);
        SampleFile.Write(file, samples);
        Console.WriteLine($"Wrote {samples.Count} samples to {outputPath}");
        return 0;
    }
}
