using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface IVocabularyService
{
    /// <summary>The topics of one JLPT level with their lessons, in teaching order.</summary>
    IReadOnlyList<VocabularyTopicDto> GetTopics(int level);

    VocabularyLessonDto? Get(string slug);
}
