using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Interfaces.Providers;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Tests.Fakes;

namespace Sumi.Tests;

/// <summary>The real app without its database: writing attempts and samples are kept in memory.</summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeWritingAttemptRecorder Recorder { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so a developer's user-secrets never reach the tests.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Host=unused.invalid");
        builder.ConfigureTestServices(services =>
        {
            var samples = new FakeStrokeSampleRepository();
            services.AddSingleton<IWritingAttemptRecorder>(Recorder);
            services.AddSingleton<IStrokeSampleRepository>(samples);
            services.AddSingleton<IUnitOfWork>(samples);
        });
    }
}
