using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace Sumi.DataPipeline;

/// <summary>Reads JMdict_e.gz, which unlike the JSON editions says how common a word is.</summary>
public static class JmdictReader
{
    public const int MaxMeanings = 5;

    public static IEnumerable<XElement> ReadEntries(string dir)
    {
        using var zip = new GZipStream(File.OpenRead(Path.Combine(dir, "JMdict_e.gz")), CompressionMode.Decompress);
        using var reader = XmlReader.Create(zip, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, MaxCharactersFromEntities = 0 });
        reader.ReadToFollowing("entry");
        while (reader.NodeType == XmlNodeType.Element || reader.ReadToFollowing("entry"))
        {
            if (reader.Name != "entry")
                break;
            var entry = (XElement)XNode.ReadFrom(reader);
            reader.MoveToContent();
            yield return entry;
        }
    }

    public static string Id(this XElement entry) => entry.Element("ent_seq")!.Value;

    public static List<string> Meanings(this XElement entry) =>
        entry.Elements("sense").First().Elements("gloss").Select(g => g.Value).Take(MaxMeanings).ToList();

    /// <summary>Every spelling with the readings it can have.</summary>
    public static IEnumerable<(XElement Spelling, XElement Sound, string Written, string Reading)> Spellings(this XElement entry) =>
        from k in entry.Elements("k_ele")
        from r in entry.Elements("r_ele")
        where r.Element("re_nokanji") is null
        let written = k.Element("keb")!.Value
        let limits = r.Elements("re_restr").Select(e => e.Value).ToList()
        where limits.Count == 0 || limits.Contains(written)
        select (k, r, written, r.Element("reb")!.Value);

    /// <summary>
    /// Lower is more common. The nf labels count newspaper words in groups of 500; ichi1 marks basic vocabulary,
    /// which newspapers underrate. <see cref="int.MaxValue"/> means not common.
    /// </summary>
    public static int Rank(IEnumerable<XElement> labels)
    {
        var names = labels.Select(l => l.Value).ToList();
        if (!names.Any(n => n is "ichi1" or "news1" or "spec1" or "spec2" or "gai1"))
            return int.MaxValue;
        var newspaper = names.Where(n => n.StartsWith("nf")).Select(n => int.Parse(n[2..])).DefaultIfEmpty(49).Min();
        return names.Contains("ichi1") ? newspaper : newspaper + 25;
    }
}
