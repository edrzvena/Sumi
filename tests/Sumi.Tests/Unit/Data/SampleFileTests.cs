using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Infrastructure.Data.Samples;

namespace Sumi.Tests.Unit.Data;

public class SampleFileTests
{
    [Fact]
    public void Samples_survive_being_written_and_read()
    {
        var sample = new StrokeSample
        {
            Id = 7,
            Writer = "A1",
            Char = "い",
            Expected = StrokeStatus.WrongOrder,
            TargetStroke = 0,
            InputDevice = InputDevice.Stylus,
            RawStrokes = [[new(1.25, 2), new(3, 4)], [new(5, 6), new(7, 8)]],
            CreatedAt = DateTimeOffset.UnixEpoch,
        };
        using var stream = new MemoryStream();

        SampleFile.Write(stream, [sample, sample]);
        stream.Position = 0;
        var read = SampleFile.Read(stream);

        Assert.Equal(2, read.Count);
        Assert.Equivalent(sample, read[0], strict: true);
    }
}
