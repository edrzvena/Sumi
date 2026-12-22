using Sumi.Core.Dtos;
using Sumi.Core.Entities;

namespace Sumi.Core.Mappers;

public static class ReadingMapper
{
    public static ReadingDto ToDto(this Reading reading) => new(reading.Text, reading.Sound, reading.Kind, reading.Meaning);
}
