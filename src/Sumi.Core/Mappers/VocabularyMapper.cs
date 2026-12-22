using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Core.Mappers;

public static class VocabularyMapper
{
    public static SentenceDto ToDto(this Sentence sentence) => new(sentence.Meaning, sentence.Furigana.ToDtos());

    /// <summary>Asks what the word means.</summary>
    public static ReadingDto ToReading(this DictionaryWord word) =>
        new(word.Written, word.ToDto().Meaning, ReadingKind.Vocabulary, null, word.Furigana.ToDtos());

    /// <summary>Asks what the sentence means.</summary>
    public static ReadingDto ToReading(this Sentence sentence) =>
        new(string.Concat(sentence.Furigana.Select(f => f.Text)), sentence.Meaning, ReadingKind.Sentence, null, sentence.Furigana.ToDtos());
}
