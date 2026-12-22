using Sumi.Core.Dtos;
using Sumi.Core.Entities;

namespace Sumi.Core.Mappers;

public static class StrokePointMapper
{
    public static IReadOnlyList<StrokePoint> ToEntities(this IReadOnlyList<StrokePointDto> points) =>
        points.Select(p => new StrokePoint(p.X, p.Y)).ToArray();
}
