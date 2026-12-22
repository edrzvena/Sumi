using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Providers;

public interface IWritingAttemptRecorder
{
    /// <summary>Stores the attempt. Never throws: losing one must not interrupt the writer.</summary>
    Task RecordAsync(WritingAttempt attempt);
}
