using System.Collections.Concurrent;
using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Providers;

namespace Sumi.Tests.Fakes;

public sealed class FakeWritingAttemptRecorder : IWritingAttemptRecorder
{
    public ConcurrentQueue<WritingAttempt> Attempts { get; } = new();

    public Task RecordAsync(WritingAttempt attempt)
    {
        Attempts.Enqueue(attempt);
        return Task.CompletedTask;
    }
}
