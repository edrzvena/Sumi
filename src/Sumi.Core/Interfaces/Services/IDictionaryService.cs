using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface IDictionaryService
{
    /// <summary>Parts to search by, in order of stroke count.</summary>
    IReadOnlyList<KanjiPartDto> Parts { get; }

    KanjiPageDto? GetKanji(string character);

    /// <summary>A lesson without a quiz, to write one kanji; null when its strokes are unknown.</summary>
    LessonDto? GetPractice(string character);

    /// <param name="text">A meaning in Indonesian or English, or Japanese text.</param>
    /// <param name="reading">The text as kana, when it can be read that way.</param>
    DictionaryResultsDto Search(string text, string? reading);

    PartsResultDto FindByParts(IReadOnlyList<string> parts);

    /// <summary>Characters that look most like a drawing, whatever its stroke order.</summary>
    IReadOnlyList<KanjiSummaryDto> Recognize(IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes);
}
