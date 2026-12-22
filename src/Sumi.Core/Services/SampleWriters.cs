namespace Sumi.Core.Services;

public static class SampleWriters
{
    /// <summary>Codes starting with this belong to scripts. Their samples say nothing about how people write.</summary>
    public const string BotPrefix = "BOT-";

    public static bool IsBot(string writer) => writer.StartsWith(BotPrefix, StringComparison.Ordinal);
}
