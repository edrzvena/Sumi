using System.Text.RegularExpressions;
using MeCab;
using Sumi.Core.Entities;
using Sumi.Core.Helpers;

namespace Sumi.DataPipeline;

/// <summary>
/// Picks an example sentence for each word from TALPCo (https://github.com/matbahasa/TALPCo, CC BY 4.0): Nomoto, Okano,
/// Moeljadi and Sawada (2018), "TUFS Asian Language Parallel Corpus (TALPCo)". The corpus has no readings, so MeCab
/// works them out and <see cref="Corrections"/> fixes the ones it gets wrong. A sentence that stays doubtful is left out.
/// </summary>
public static partial class SentenceReader
{
    private const int MaxTokensPerWord = 4;
    private const string ToDie = "1310730"; // 死ぬ, too grim to learn other words with

    /// <summary>Readings that MeCab gets wrong in this corpus. Every reading here is the one JMdict lists for the word.</summary>
    private static readonly Dictionary<string, string> Corrections = new()
    {
        ["日本"] = "にほん", ["日本人"] = "にほんじん", ["大勢"] = "おおぜい", ["辺"] = "へん", ["角"] = "かど", ["店"] = "みせ",
        ["国"] = "くに", ["今"] = "いま", ["方"] = "かた", ["弾き"] = "ひき", ["辛い"] = "からい", ["辛く"] = "からく",
        ["開い"] = "あい", ["開き"] = "あき", ["行っ"] = "いっ",
    };

    /// <summary>Counted, or read in a way that depends on the neighbours.</summary>
    [GeneratedRegex("何(月|日|時|分|でも)|(日本|一日)中|春風|来られ")]
    private static partial Regex Doubtful();

    [GeneratedRegex(@"[\u4e00-\u9fff々]")]
    private static partial Regex Kanji();

    [GeneratedRegex(@"^([^\u4e00-\u9fff々]*)(.*?)([^\u4e00-\u9fff々]*)$")]
    private static partial Regex Edges();

    /// <param name="Spellings">Every way to write it with kanji.</param>
    public sealed record KnownWord(int Level, DictionaryWord Word, IReadOnlyList<string> Spellings);

    /// <summary>Returns sentences by JMdict number.</summary>
    public static Dictionary<string, Sentence> Read(
        string datasetsDir, Dictionary<(string, string), IReadOnlyList<FuriganaPart>> furigana, IReadOnlyList<KnownWord> vocabulary)
    {
        var bySpelling = vocabulary
            .SelectMany(w => w.Spellings.Append(w.Word.Written).Append(w.Word.Reading).Distinct(), (w, spelling) => (spelling, w))
            .ToLookup(p => p.spelling, p => p.w);
        var meanings = ReadLines(datasetsDir, "data_ind.txt").ToDictionary(l => l.Id, l => l.Text);

        var usable = new List<(Sentence Sentence, int Level, HashSet<string> Words)>();
        var unknown = new Dictionary<string, int>();
        var (total, doubtful) = (0, 0);
        using var tagger = MeCabTagger.Create();
        foreach (var (id, text) in ReadLines(datasetsDir, "data_jpn.txt"))
        {
            total++;
            var plain = text.Replace(" ", "");
            var tokens = tagger.ParseToNodes(plain).Where(n => n.CharType > 0).Select(ToToken).ToList();
            if (Doubtful().IsMatch(plain) || tokens.Any(t => t.Group == "数" || t.Reading is null) || !meanings.ContainsKey(id))
            {
                doubtful++;
                continue;
            }
            for (var i = 0; i < tokens.Count; i++)
            {
                // 降り is ふり for rain and snow, おり for getting off.
                if (tokens[i].Surface == "降り")
                {
                    tokens[i] = tokens.Take(i).Any(t => t.Surface is "雨" or "雪")
                        ? tokens[i] with { Reading = "ふり", Base = "降る" }
                        : tokens[i] with { Reading = "おり", Base = "降りる" };
                }
                // 何 is なん before です and なに before particles.
                if (tokens[i].Surface == "何")
                    tokens[i] = tokens[i] with { Reading = i + 1 < tokens.Count && tokens[i + 1].Base == "です" ? "なん" : "なに" };
            }

            var parts = tokens.Select(t => Split(t, furigana)).ToList();
            if (parts.Any(p => p is null) || string.Concat(tokens.Select(t => t.Surface)) != plain)
            {
                doubtful++;
                continue;
            }
            var (words, missing) = FindWords(tokens, bySpelling);
            if (missing.Count > 0)
            {
                missing.ForEach(m => unknown[m] = unknown.GetValueOrDefault(m) + 1);
                continue;
            }
            usable.Add((new Sentence(id, meanings[id], WithSpaces(text, tokens, parts!)), words.Min(w => w.Level), words.Select(w => w.Id).ToHashSet()));
        }
        Console.WriteLine($"{usable.Count} of {total} sentences are usable, {doubtful} have a doubtful reading; not in any level: "
            + string.Join(" ", unknown.OrderByDescending(u => u.Value).Take(40).Select(u => $"{u.Key}{u.Value}")));

        // The shortest one that needs no harder word, preferring sentences that no other word uses yet.
        var used = new HashSet<string>();
        var chosen = new Dictionary<string, Sentence>();
        foreach (var word in vocabulary)
        {
            var best = usable
                .Where(s => s.Level >= word.Level && s.Words.Contains(word.Word.Id) && s.Words.Count > 1)
                .Where(s => !s.Words.Contains(ToDie) || word.Word.Id == ToDie)
                .OrderBy(s => used.Contains(s.Sentence.Id))
                .ThenBy(s => s.Sentence.Furigana.Sum(f => f.Text.Length))
                .Select(s => s.Sentence)
                .FirstOrDefault();
            if (best is null)
                continue;
            used.Add(best.Id);
            chosen[word.Word.Id] = best;
        }
        return chosen;
    }

    private static IEnumerable<(string Id, string Text)> ReadLines(string dir, string file) =>
        File.ReadLines(Path.Combine(dir, "talpco", file))
            .Select(l => l.Trim('\uFEFF').Split('\t', 2))
            .Where(l => l.Length == 2)
            .Select(l => (l[0].Trim(), l[1].Trim().Replace('\u3000', ' ')));

    /// <param name="Reading">In hiragana, or null for kanji that MeCab does not know.</param>
    private sealed record Token(string Surface, string Kind, string Group, string Base, string? Reading)
    {
        /// <summary>イ is a Korean surname here.</summary>
        public bool IsName => Group == "固有名詞" || Surface == "イ";

        /// <summary>Particles, endings and punctuation, which are grammar and not vocabulary.</summary>
        public bool IsGrammar => Kind is "助詞" or "助動詞" or "記号" or "接頭詞" or "フィラー" || Group is "非自立" or "接尾";
    }

    private static Token ToToken(MeCabNode node)
    {
        var fields = node.Feature.Split(',');
        var reading = Corrections.GetValueOrDefault(node.Surface)
            ?? (fields.Length > 7 ? Kana.ToHiragana(fields[7]) : Kanji().IsMatch(node.Surface) ? null : node.Surface);
        return new Token(node.Surface, fields[0], fields[1], fields[6] == "*" ? node.Surface : fields[6], reading);
    }

    /// <summary>Puts hiragana above the kanji of one token; null when it is unclear which part belongs where.</summary>
    private static IReadOnlyList<FuriganaPart>? Split(Token token, Dictionary<(string, string), IReadOnlyList<FuriganaPart>> furigana)
    {
        if (!Kanji().IsMatch(token.Surface))
            return [new FuriganaPart(token.Surface, null)];
        if (furigana.TryGetValue((token.Surface, token.Reading!), out var known))
            return known;

        var edges = Edges().Match(token.Surface);
        var (start, middle, end) = (edges.Groups[1].Value, edges.Groups[2].Value, edges.Groups[3].Value);
        var isPlain = middle.All(c => Kanji().IsMatch(c.ToString()));
        var fits = token.Reading!.Length > start.Length + end.Length
            && token.Reading.StartsWith(Kana.ToHiragana(start)) && token.Reading.EndsWith(Kana.ToHiragana(end));
        if (!isPlain || !fits)
            return null;
        FuriganaPart[] parts = [new(start, null), new(middle, token.Reading[start.Length..^end.Length]), new(end, null)];
        return parts.Where(p => p.Text != "").ToList();
    }

    /// <summary>Finds the longest vocabulary word at each place, and the words that no level lists.</summary>
    private static (List<(int Level, string Id)> Words, List<string> Missing) FindWords(List<Token> tokens, ILookup<string, KnownWord> bySpelling)
    {
        var (words, missing) = (new List<(int, string)>(), new List<string>());
        for (var i = 0; i < tokens.Count;)
        {
            var length = Math.Min(MaxTokensPerWord, tokens.Count - i);
            List<KnownWord> found = [];
            for (; length > 0; length--)
            {
                var span = tokens.GetRange(i, length);
                if (span.All(t => t.IsGrammar) || span[0].Kind is "助詞" or "助動詞" or "記号" || span.Any(t => t.IsName && !Kanji().IsMatch(t.Surface)))
                    continue;
                var surface = string.Concat(span.Select(t => t.Surface));
                var dictionaryForm = string.Concat(span.SkipLast(1).Select(t => t.Surface)) + span[^1].Base;
                var reading = string.Concat(span.Select(t => t.Reading));
                found = bySpelling[dictionaryForm].Concat(bySpelling[surface]).Distinct()
                    // こんばんは is also written 今晩は, but 今晩は in a sentence means "tonight".
                    .Where(w => span[^1].Kind != "助詞" || w.Word.Written == surface)
                    .Where(w => dictionaryForm == "来る" || Kana.ToHiragana(w.Word.Reading)[0] == reading[0])
                    .ToList();
                if (found.Count > 0)
                    break;
            }
            if (found.Count > 0)
            {
                // Words that are written alike cannot be told apart, so they get no example from here.
                words.Add((found.Max(w => w.Level), found.Count == 1 ? found[0].Word.Id : ""));
                i += length;
                continue;
            }
            if (tokens[i] is { IsGrammar: false, IsName: false })
                missing.Add(tokens[i].Base);
            i++;
        }
        if (words.Count == 0)
            missing.Add("(nothing)");
        return (words, missing);
    }

    /// <summary>Puts back the spaces between phrases, which the corpus has and which help beginners.</summary>
    private static List<FuriganaPart> WithSpaces(string text, List<Token> tokens, List<IReadOnlyList<FuriganaPart>> parts)
    {
        var result = new List<FuriganaPart>();
        var position = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            foreach (var part in parts[i])
            {
                if (part.Ruby is null && result.Count > 0 && result[^1].Ruby is null)
                    result[^1] = new FuriganaPart(result[^1].Text + part.Text, null);
                else
                    result.Add(part);
            }
            // A space inside a token is skipped.
            foreach (var _ in tokens[i].Surface)
            {
                while (text[position] == ' ')
                    position++;
                position++;
            }
            if (position < text.Length && text[position] == ' ')
            {
                if (result[^1].Ruby is null)
                    result[^1] = new FuriganaPart(result[^1].Text + " ", null);
                else
                    result.Add(new FuriganaPart(" ", null));
            }
        }
        return result;
    }
}
