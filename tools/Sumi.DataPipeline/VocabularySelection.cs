namespace Sumi.DataPipeline;

/// <summary>Reads <c>vocabulary-selection.txt</c>, the beginner words by topic with their Indonesian meanings.</summary>
public static class VocabularySelection
{
    public static IEnumerable<SelectedWord> Read()
    {
        var (level, topic) = (0, "");
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "vocabulary-selection.txt")))
        {
            if (line.StartsWith("= N"))
            {
                (level, topic) = (line[3] - '0', line[5..].Trim());
            }
            else if (line.Length > 0 && line[0] != '#')
            {
                var fields = line.Split('|', StringSplitOptions.TrimEntries);
                yield return new SelectedWord(level, topic, fields[0], fields[1], fields[2], fields[3]);
            }
        }
    }

    public sealed record SelectedWord(int Level, string Topic, string Id, string Written, string Reading, string Meaning);
}
