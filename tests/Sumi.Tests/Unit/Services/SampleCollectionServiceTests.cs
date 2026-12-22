using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Fakes;

namespace Sumi.Tests.Unit.Services;

public class SampleCollectionServiceTests
{
    private readonly FakeStrokeSampleRepository _samples = new();

    private SampleCollectionService Service => new(
        new SeedLessonRepository(), new SeedCharacterRepository(), _samples, _samples, TimeProvider.System);

    private static StrokePointDto[][] Write(int count) =>
        Enumerable.Range(0, count).Select(i => new StrokePointDto[] { new(i, 0), new(i, 50) }).ToArray();

    private Task<SampleProgressDto?> Save(string writer, SampleTaskDto task, int? strokes = null) =>
        Service.SaveAsync(
            writer, task.Character, task.Expected, task.TargetStroke, Write(strokes ?? task.Strokes.Count), InputDevice.Touch);

    private async Task<List<SampleTaskDto>> FinishAll(string writer)
    {
        var tasks = new List<SampleTaskDto>();
        var progress = await Service.GetProgressAsync(writer);
        while (progress.Next is { } task)
        {
            Assert.Equal(tasks.Count, progress.Done);
            tasks.Add(task);
            progress = (await Save(writer, task))!;
        }
        return tasks;
    }

    [Fact]
    public async Task Each_writer_gives_two_samples_per_category_for_the_first_ten_letters()
    {
        var tasks = await FinishAll("A1");

        Assert.Equal("あいうえおかきくけこ", string.Concat(tasks.Select(t => t.Character).Distinct()));
        foreach (var group in tasks.GroupBy(t => (t.Character, t.Expected)))
            Assert.Equal(2, group.Count());

        // く has a single stroke, so its order cannot be wrong.
        Assert.Equal((10 * 4 - 1) * 2, tasks.Count);
        Assert.DoesNotContain(tasks, t => t.Character == "く" && t.Expected == StrokeStatus.WrongOrder);
        Assert.Equal(tasks.Count, _samples.Saved.Count);
    }

    [Fact]
    public async Task Target_stroke_always_exists_and_can_be_swapped_with_the_next_for_wrong_order()
    {
        foreach (var task in await FinishAll("A1"))
        {
            if (task.Expected == StrokeStatus.Correct)
            {
                Assert.Null(task.TargetStroke);
                continue;
            }
            var last = task.Expected == StrokeStatus.WrongOrder ? task.Strokes.Count - 2 : task.Strokes.Count - 1;
            Assert.InRange(task.TargetStroke!.Value, 0, last);
        }
    }

    [Fact]
    public async Task Different_writers_get_different_target_strokes()
    {
        var first = (await FinishAll("A1")).Select(t => t.TargetStroke);
        var second = (await FinishAll("A2")).Select(t => t.TargetStroke);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task Saved_sample_carries_its_label()
    {
        await Save("a1", (await Service.GetProgressAsync("a1")).Next!);
        var task = (await Service.GetProgressAsync("A1")).Next!;
        await Save(" A1 ", task);

        var sample = _samples.Saved[1];
        Assert.Equal(("A1", "あ", StrokeStatus.ReversedDirection, task.TargetStroke),
            (sample.Writer, sample.Char, sample.Expected, sample.TargetStroke));
        Assert.Contains($"goresan ke-{task.TargetStroke + 1}", task.Instruction);
        Assert.Equal(3, sample.RawStrokes.Count);
    }

    [Fact]
    public async Task Sending_the_same_sample_twice_stores_it_once()
    {
        var task = (await Service.GetProgressAsync("A1")).Next!;
        await Save("A1", task);
        var progress = await Save("A1", task);

        Assert.Single(_samples.Saved);
        Assert.Equal(1, progress!.Done);
    }

    [Fact]
    public async Task Sample_with_missing_or_extra_strokes_is_refused()
    {
        var task = (await Service.GetProgressAsync("A1")).Next!;

        Assert.Null(await Save("A1", task, strokes: 2));
        Assert.Null(await Save("A1", task, strokes: 4));
        Assert.Empty(_samples.Saved);
    }
}
