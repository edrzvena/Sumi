namespace Sumi.DataPipeline;

public static class Batches
{
    /// <summary>Splits a list into parts of at most <paramref name="max"/> that differ by one at most, so no lesson is left with a single item.</summary>
    public static IEnumerable<List<T>> SplitEvenly<T>(this IReadOnlyList<T> items, int max)
    {
        var count = (items.Count + max - 1) / max;
        return Enumerable.Range(0, count).Select(i =>
        {
            var start = i * items.Count / count;
            return items.Skip(start).Take((i + 1) * items.Count / count - start).ToList();
        });
    }
}
