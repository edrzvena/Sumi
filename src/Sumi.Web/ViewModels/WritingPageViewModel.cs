namespace Sumi.Web.ViewModels;

/// <param name="Sound">How the character is read, in Latin letters.</param>
public sealed record WritingPageViewModel(string Character, string Sound, int StrokeCount);
