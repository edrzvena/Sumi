namespace Sumi.Core.Entities;

/// <summary>A step in the learning journey, made of lessons.</summary>
public sealed class Stage
{
    public required int Order { get; init; }

    public required string Title { get; init; }

    /// <summary>What the learner can do after this stage, continuing "Setelah tahap ini kamu bisa ...".</summary>
    public required string Achievement { get; init; }
}
