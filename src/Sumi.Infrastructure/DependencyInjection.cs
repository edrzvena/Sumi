using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sumi.Core.Interfaces.Providers;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Options;
using Sumi.Core.Services;
using Sumi.Infrastructure.Data;
using Sumi.Infrastructure.Providers;
using Sumi.Infrastructure.Repositories;

namespace Sumi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var grading = configuration.GetSection(StrokeGradingOptions.SectionName).Get<StrokeGradingOptions>()
            ?? throw new InvalidOperationException($"Configuration section '{StrokeGradingOptions.SectionName}' is missing.");

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing. See README.md for the setup.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IStrokeSampleRepository, StrokeSampleRepository>();
        services.AddScoped<IWritingAttemptRecorder, WritingAttemptRecorder>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new StrokeGrader(grading));
        services.AddSingleton<ICharacterRepository, SeedCharacterRepository>();
        services.AddSingleton<GradingEvaluator>();
        services.AddSingleton<ILessonRepository, SeedLessonRepository>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<ISampleCollectionService, SampleCollectionService>();
        services.AddScoped<IWritingPracticeService, WritingPracticeService>();
        return services;
    }
}
