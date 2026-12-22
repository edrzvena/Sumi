using Microsoft.Extensions.Logging;
using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Providers;
using Sumi.Infrastructure.Data;

namespace Sumi.Infrastructure.Providers;

public sealed class WritingAttemptRecorder(AppDbContext dbContext, ILogger<WritingAttemptRecorder> logger)
    : IWritingAttemptRecorder
{
    // The writer is waiting for a verdict, so a slow database is given up on quickly.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public async Task RecordAsync(WritingAttempt attempt)
    {
        using var cancellation = new CancellationTokenSource(Timeout);
        try
        {
            dbContext.WritingAttempts.Add(attempt);
            await dbContext.SaveChangesAsync(cancellation.Token);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "A writing attempt for {Character} was not stored", attempt.Char);
        }
    }
}
