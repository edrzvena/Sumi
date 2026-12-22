namespace Sumi.Core.Entities;

/// <summary>A few words to learn in one sitting.</summary>
/// <param name="Level">Estimated JLPT level, from 5 (easiest) to 1.</param>
/// <param name="Topic">Indonesian title shared by the lessons of one group.</param>
public sealed record VocabularyLesson(string Slug, int Level, string Topic, IReadOnlyList<VocabularyWord> Words);

/// <param name="Example">A sentence that uses the word and nothing harder, when there is one.</param>
public sealed record VocabularyWord(DictionaryWord Word, Sentence? Example);

/// <param name="Id">Number in TALPCo.</param>
/// <param name="Meaning">In Indonesian.</param>
/// <param name="Furigana">The whole sentence, with a space between phrases.</param>
public sealed record Sentence(string Id, string Meaning, IReadOnlyList<FuriganaPart> Furigana);
