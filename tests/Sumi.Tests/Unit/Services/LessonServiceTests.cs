using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Fakes;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class LessonServiceTests
{
    private static Lesson Lesson(string slug, Reading[] letters, Reading[] quiz, int stage = 1, ContentStatus status = ContentStatus.Draft, int? level = null) =>
        new() { Slug = slug, Stage = stage, Level = level, Status = status, Letters = letters, Quiz = quiz };

    private static readonly LessonService Service = new(
        new FakeLessonRepository(
            Lesson("satu", [new("x", "eks")], [new("x", "eks")]),
            Lesson("dua", [], [new("xx", "eks-eks"), new("y", "eks")], 2, ContentStatus.Reviewed)),
        new FakeCharacterRepository(Strokes.Character(Strokes.Line((1, 2), (3, 4)))),
        new SeedKanjiRepository());

    [Fact]
    public void Groups_lessons_by_stage_in_teaching_order()
    {
        var stages = Service.GetStages(5);

        Assert.Equal(["Tahap 1", "Tahap 2"], stages.Select(s => s.Title));
        Assert.Equal(["satu", "dua"], stages.Select(s => Assert.Single(s.Lessons).Slug));
    }

    [Fact]
    public void Lesson_carries_reference_strokes_for_each_letter()
    {
        var letter = Assert.Single(Service.Get("satu")!.Letters);

        Assert.Equal(("x", "eks"), (letter.Character, letter.Sound));
        Assert.Equal([new StrokePointDto(1, 2), new StrokePointDto(3, 4)], Assert.Single(letter.Strokes));
    }

    [Fact]
    public void Quiz_choices_come_from_this_and_earlier_lessons_without_repeats()
    {
        Assert.Equal(["x"], Service.Get("satu")!.Known.Select(r => r.Text));
        Assert.Equal(["x", "xx", "y"], Service.Get("dua")!.Known.Select(r => r.Text));
    }

    [Fact]
    public void Lesson_points_to_the_next_one_until_the_last()
    {
        Assert.Equal("dua", Service.Get("satu")!.NextSlug);
        Assert.Null(Service.Get("dua")!.NextSlug);
    }

    [Fact]
    public void Lists_only_the_lessons_of_the_chosen_level()
    {
        var service = Levels();

        Assert.Equal([["kana"], ["n5"]], service.GetStages(5).Select(s => s.Lessons.Select(l => l.Slug)));
        Assert.Equal([["kana"], ["n4"]], service.GetStages(4).Select(s => s.Lessons.Select(l => l.Slug)));
    }

    [Fact]
    public void After_the_kana_the_learner_chooses_what_comes_next()
    {
        Assert.Null(Levels().Get("kana")!.NextSlug);
        Assert.Equal("n4", Levels().Get("n5")!.NextSlug);
    }

    private static LessonService Levels() => new(
        new FakeLessonRepository(Lesson("kana", [], []), Lesson("n5", [], [], 2, level: 5), Lesson("n4", [], [], 2, level: 4)),
        new FakeCharacterRepository(),
        new SeedKanjiRepository());

    [Fact]
    public void Only_reviewed_content_counts_as_reviewed()
    {
        Assert.False(Service.Get("satu")!.IsReviewed);
        Assert.True(Service.Get("dua")!.IsReviewed);
    }

    [Fact]
    public void Unknown_lesson_gives_nothing()
    {
        Assert.Null(Service.Get("tiga"));
    }
}
