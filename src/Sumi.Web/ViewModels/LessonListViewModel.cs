using Sumi.Core.Dtos;

namespace Sumi.Web.ViewModels;

/// <param name="Level">The JLPT level shown for words and kanji, from 5 (easiest) to 1.</param>
public sealed record LessonListViewModel(IReadOnlyList<StageDto> Stages, int Level, IReadOnlyList<VocabularyTopicDto> Topics);
