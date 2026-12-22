using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Interfaces.Providers;
using Sumi.Tests.Fakes;

namespace Sumi.Tests;

/// <summary>The real app without its database: writing attempts are kept in memory.</summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeWritingAttemptRecorder Recorder { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so a developer's user-secrets never reach the tests.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Host=unused.invalid");
        builder.ConfigureTestServices(services => services.AddSingleton<IWritingAttemptRecorder>(Recorder));
    }
}
