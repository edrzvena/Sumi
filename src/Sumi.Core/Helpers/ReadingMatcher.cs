namespace Sumi.Core.Helpers;

/// <summary>Finds which listed reading of a kanji a word uses. It only sorts words; it never forms a reading.</summary>
public static class ReadingMatcher
{
    private const string Voiced = "がぎぐげござじずぜぞだぢづでどばびぶべぼぱぴぷぺぽ";
    private const string Plain = "かきくけこさしすせそたちつてとはひふへほはひふへほ";

    /// <param name="ruby">The hiragana above the kanji in the word.</param>
    /// <param name="readings">On'yomi in katakana and kun'yomi with a dot before the okurigana.</param>
    /// <returns>The reading, or null when none fits.</returns>
    public static string? Find(string ruby, IReadOnlyList<string> readings) =>
        readings.FirstOrDefault(r => Stem(r) == ruby) ?? readings.FirstOrDefault(r => IsChanged(Stem(r), ruby));

    /// <summary>The part of a reading that belongs to the kanji itself, in hiragana.</summary>
    public static string Stem(string reading) => Kana.ToHiragana(reading.Split('.')[0].Trim('-'));

    /// <summary>In compounds the first sound may become voiced (かみ, がみ) and the last one doubled (がく, がっ).</summary>
    private static bool IsChanged(string stem, string ruby)
    {
        if (stem.Length == 0 || stem.Length != ruby.Length || Unvoice(stem[0]) != Unvoice(ruby[0]))
            return false;
        if (stem.Length == 1)
            return true;
        return stem[1..^1] == ruby[1..^1] && (stem[^1] == ruby[^1] || (ruby[^1] == 'っ' && "つちくき".Contains(stem[^1])));
    }

    private static char Unvoice(char kana) => Voiced.IndexOf(kana) is >= 0 and var i ? Plain[i] : kana;
}
