using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Services;
using Sumi.Infrastructure;

namespace Sumi.DataPipeline;

/// <summary>Connects to the app's database with the app's own settings.</summary>
public static class SampleDatabase
{
    public static ServiceProvider BuildServices()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddUserSecrets(typeof(SampleDatabase).Assembly)
            .AddEnvironmentVariables()
            .Build();
        return new ServiceCollection().AddLogging().AddInfrastructure(configuration).BuildServiceProvider();
    }

    /// <summary>Reads the samples written by people, and says so when there are none or some were left out.</summary>
    public static async Task<IReadOnlyList<StrokeSample>> GetHumanSamplesAsync(IServiceProvider services)
    {
        var all = await services.GetRequiredService<IStrokeSampleRepository>().GetAllAsync();
        var human = all.Where(s => !SampleWriters.IsBot(s.Writer)).ToList();

        if (human.Count < all.Count)
            Console.WriteLine($"Ignoring {all.Count - human.Count} computer-made samples ({SampleWriters.BotPrefix}*).");
        if (human.Count == 0)
            Console.Error.WriteLine("No handwriting yet. Collect it at /samples first.");
        return human;
    }
}
