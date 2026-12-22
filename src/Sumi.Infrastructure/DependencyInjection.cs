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

        var reviews = configuration.GetSection(ReviewOptions.SectionName).Get<ReviewOptions>()
            ?? throw new InvalidOperationException($"Configuration section '{ReviewOptions.SectionName}' is missing.");

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing. Set it with: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\" --project src/Sumi.Web");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IStrokeSampleRepository, StrokeSampleRepository>();
        services.AddScoped<IWritingAttemptRecorder, WritingAttemptRecorder>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new StrokeGrader(grading));
        services.AddSingleton(reviews);
        services.AddSingleton(new FsrsScheduler(reviews));
        services.AddSingleton<ICharacterRepository, SeedCharacterRepository>();
        services.AddSingleton<IKanjiRepository, SeedKanjiRepository>();
        services.AddSingleton<IDictionaryRepository, SeedDictionaryRepository>();
        services.AddSingleton<KanjiRecognizer>();
        services.AddSingleton<IDictionaryService, DictionaryService>();
        services.AddSingleton<GradingEvaluator>();
        services.AddSingleton<ILessonRepository, SeedLessonRepository>();
        services.AddSingleton<IVocabularyRepository, SeedVocabularyRepository>();
        services.AddSingleton<IVocabularyService, VocabularyService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddSingleton<IReviewService, ReviewService>();
        services.AddScoped<ISampleCollectionService, SampleCollectionService>();
        services.AddScoped<IWritingPracticeService, WritingPracticeService>();
        return services;
    }
}
