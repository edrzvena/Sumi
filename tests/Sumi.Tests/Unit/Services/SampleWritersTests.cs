using Sumi.Core.Services;

namespace Sumi.Tests.Unit.Services;

public class SampleWritersTests
{
    [Theory]
    [InlineData("BOT-1", true)]
    [InlineData("A1", false)]
    [InlineData("BOTAK", false)]
    public void Only_the_bot_prefix_marks_computer_made_samples(string writer, bool isBot)
    {
        Assert.Equal(isBot, SampleWriters.IsBot(writer));
    }
}
