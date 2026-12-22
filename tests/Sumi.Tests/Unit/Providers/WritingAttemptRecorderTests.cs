using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Infrastructure.Data;
using Sumi.Infrastructure.Providers;

namespace Sumi.Tests.Unit.Providers;

public class WritingAttemptRecorderTests
{
    private sealed class ListLogger : ILogger<WritingAttemptRecorder>
    {
        public List<LogLevel> Levels { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? e, Func<TState, Exception?, string> f) =>
            Levels.Add(level);
    }

    [Fact]
    public async Task Unreachable_database_is_logged_and_never_disturbs_the_writer()
    {
        // Port 1 refuses connections.
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=127.0.0.1;Port=1").Options;
        await using var dbContext = new AppDbContext(options);
        var logger = new ListLogger();

        await new WritingAttemptRecorder(dbContext, logger).RecordAsync(new WritingAttempt
        {
            Char = "あ",
            Mode = PracticeMode.Guided,
            InputDevice = InputDevice.Touch,
            Strictness = Strictness.Loose,
            RawStrokes = [[new StrokePoint(1, 2)]],
            Result = [],
            CreatedAt = DateTimeOffset.UnixEpoch,
        });

        Assert.Equal([LogLevel.Error], logger.Levels);
    }
}
