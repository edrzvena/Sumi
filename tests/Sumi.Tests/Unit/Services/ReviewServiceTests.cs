using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class ReviewServiceTests
{
    private static readonly ReviewService Service = new(
        new SeedLessonRepository(), new SeedCharacterRepository(), new SeedDictionaryRepository(), new SeedVocabularyRepository(), new FsrsScheduler(AppSettings.Reviews()),
        AppSettings.Reviews(), TimeProvider.System);

    private static double Stability(ReviewKind kind = ReviewKind.Write, bool passed = true, bool mistake = false, double? seconds = null) =>
        Assert.Single(Service.Schedule([new ReviewResultDto("あ", kind, null, passed, mistake, seconds)])).Memory.Stability;

    [Fact]
    public void Failing_struggling_passing_and_passing_fast_are_rated_apart()
    {
        double[] stabilities = [Stability(passed: false), Stability(mistake: true), Stability(seconds: 60), Stability(seconds: 1)];

        Assert.Equal(stabilities.Order(), stabilities);
        Assert.Equal(4, stabilities.Distinct().Count());
    }

    [Fact]
    public void Mistake_is_never_easy_and_neither_is_multiple_choice()
    {
        Assert.Equal(Stability(mistake: true), Stability(mistake: true, seconds: 1));
        Assert.Equal(Stability(ReviewKind.Read), Stability(ReviewKind.Read, seconds: 1));
        Assert.Equal(Stability(ReviewKind.Listen), Stability(ReviewKind.Listen, seconds: 1));
    }

    [Fact]
    public void Scheduled_review_is_due_after_its_interval_and_keeps_its_identity()
    {
        var scheduled = Assert.Single(Service.Schedule([new ReviewResultDto("きゃ", ReviewKind.Read, null, true, false, null)]));

        Assert.Equal(("きゃ", ReviewKind.Read), (scheduled.Item, scheduled.Kind));
        Assert.Equal(TimeSpan.FromDays(2), scheduled.DueAt - scheduled.Memory.ReviewedAt);
    }

    [Fact]
    public void Card_names_the_script_and_carries_strokes_only_for_single_letters()
    {
        var cards = Service.GetCards(["ア", "きゃ", "missing"], [], []).Cards;

        Assert.Equal([("ア", "a", "katakana", 2), ("きゃ", "kya", "hiragana", 0)],
            cards.Select(c => (c.Item, c.Sound, c.Script, c.Strokes.Count)));
    }

    [Fact]
    public void Kanji_is_asked_by_meaning_and_a_word_by_its_reading_even_when_written_alike()
    {
        var cards = Service.GetCards(["水"], ["水", "今日"], []).Cards;

        Assert.Equal([("水", "air", ReadingKind.Meaning, 4), ("水", "みず", ReadingKind.Word, 0), ("今日", "きょう", ReadingKind.Word, 0)],
            cards.Select(c => (c.Item, c.Sound, c.ReadingKind, c.Strokes.Count)));
        Assert.Equal([null, "air", "hari ini"], cards.Select(c => c.Meaning));
    }

    [Fact]
    public void Kanji_added_from_the_dictionary_can_be_reviewed()
    {
        var card = Assert.Single(Service.GetCards(["𠮟"], [], []).Cards);

        Assert.True(Service.IsKnown("𠮟", ReviewKind.Write));
        Assert.Equal((ReadingKind.Meaning, "kanji", 5), (card.ReadingKind, card.Script, card.Strokes.Count));
        Assert.NotEmpty(card.Sound);
    }

    [Fact]
    public void Words_and_characters_are_known_separately()
    {
        Assert.True(Service.IsKnown("今日", ReviewKind.Word));
        Assert.False(Service.IsKnown("今日", ReviewKind.Read));
        Assert.True(Service.IsKnown("水", ReviewKind.Write));
        Assert.False(Service.IsKnown("あ", ReviewKind.Word));
    }

    [Fact]
    public void Vocabulary_is_asked_by_meaning_and_found_by_its_number()
    {
        var word = new SeedVocabularyRepository().GetAll().First(l => l.Topic == "Perkenalan").Words[0].Word;
        var (id, written) = (word.Id, word.Written);

        var result = Service.GetCards([], [], [id, "0"]);
        var card = Assert.Single(result.Cards);

        Assert.True(Service.IsKnown(id, ReviewKind.Vocabulary));
        Assert.False(Service.IsKnown("水", ReviewKind.Vocabulary));
        Assert.Equal((id, written, ReadingKind.Vocabulary), (card.Item, card.Text, card.ReadingKind));
        Assert.Equal("saya", card.Sound);
        Assert.NotEmpty(card.Furigana!);
        Assert.True(result.Readings.Count(r => r.Kind == ReadingKind.Vocabulary) >= 4);
    }

    [Fact]
    public void Wrong_choices_come_from_nearby_lessons_to_keep_the_answer_small()
    {
        Assert.InRange(Service.GetCards(["水"], [], []).Readings.Count, 8, 100);
        Assert.InRange(Service.GetCards(["𠮟"], [], []).Readings.Count(r => r.Kind == ReadingKind.Meaning), 4, 100);
    }

    [Theory]
    [InlineData("じ", "ざ ず ぜ ぞ")]
    [InlineData("ぢ", "だ づ で ど")]
    [InlineData("か", null)]
    public void Letters_that_share_a_sound_are_told_apart_by_their_group(string letter, string? hint)
    {
        Assert.Equal(hint, Assert.Single(Service.GetCards([letter], [], []).Cards).Hint);
    }
}
