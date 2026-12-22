namespace Sumi.Core.Entities;

/// <summary>How well something is remembered, as modelled by FSRS.</summary>
/// <param name="Stability">Days until the chance of remembering drops to 90%.</param>
/// <param name="Difficulty">From 1 (easy) to 10 (hard).</param>
public sealed record MemoryState(double Stability, double Difficulty, DateTimeOffset ReviewedAt);
