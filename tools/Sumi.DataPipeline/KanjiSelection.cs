namespace Sumi.DataPipeline;

/// <summary>Reads <c>kanji-selection.txt</c>, the hand-picked beginner kanji and words with their Indonesian meanings.</summary>
public static class KanjiSelection
{
    /// <summary>Blank lines separate lessons, and the words of a kanji are indented below it.</summary>
    public static List<List<SelectedKanji>> Read()
    {
        var lessons = new List<List<SelectedKanji>>();
        var startsLesson = true;
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "kanji-selection.txt")))
        {
            if (line.StartsWith('#'))
                continue;
            if (string.IsNullOrWhiteSpace(line))
            {
                startsLesson = true;
            }
            else if (char.IsWhiteSpace(line[0]))
            {
                var fields = line.Split('|', StringSplitOptions.TrimEntries);
                lessons[^1][^1].Words.Add(new SelectedWord(fields[0], fields[1], fields[2]));
            }
            else
            {
                if (startsLesson)
                    lessons.Add([]);
                startsLesson = false;
                var fields = line.Split('=', StringSplitOptions.TrimEntries);
                lessons[^1].Add(new SelectedKanji(fields[0], fields[1], []));
            }
        }
        return lessons;
    }

    public sealed record SelectedKanji(string Char, string Meaning, List<SelectedWord> Words);

    public sealed record SelectedWord(string Written, string Reading, string Meaning);
}
