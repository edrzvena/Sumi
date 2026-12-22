using System.Text;

namespace Sumi.Core.Helpers;

public static class Kana
{
    private const int KatakanaOffset = 'ア' - 'あ';

    public static string ToHiragana(string text) =>
        string.Concat(text.Select(c => c is >= 'ァ' and <= 'ヶ' ? (char)(c - KatakanaOffset) : c));

    /// <summary>Spells hiragana in Latin letters.</summary>
    /// <param name="syllables">Sound of every kana and combination, as taught in the lessons.</param>
    public static string ToLatin(string hiragana, IReadOnlyDictionary<string, string> syllables)
    {
        var latin = new StringBuilder();
        var isDoubled = false;
        for (var i = 0; i < hiragana.Length;)
        {
            if (hiragana[i] == 'っ')
            {
                isDoubled = true;
                i++;
                continue;
            }

            var length = i + 1 < hiragana.Length && syllables.ContainsKey(hiragana.Substring(i, 2)) ? 2 : 1;
            var kana = hiragana.Substring(i, length);
            var sound = syllables.GetValueOrDefault(kana, kana);
            if (isDoubled)
                latin.Append(sound.StartsWith("ch") ? 't' : sound[0]);
            latin.Append(sound);
            isDoubled = false;
            i += length;
        }
        return latin.ToString();
    }
}
