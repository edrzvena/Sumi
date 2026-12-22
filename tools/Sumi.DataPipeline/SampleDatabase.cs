using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
}
