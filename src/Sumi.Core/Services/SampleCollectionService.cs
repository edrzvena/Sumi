using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class SampleCollectionService(
    ILessonRepository lessons,
    ICharacterRepository characters,
    IStrokeSampleRepository samples,
    IUnitOfWork unitOfWork,
    TimeProvider time)
    : ISampleCollectionService
{
    private const int LetterCount = 10;
    private const int Rounds = 2;

    private static readonly StrokeStatus[] Categories =
        [StrokeStatus.Correct, StrokeStatus.ReversedDirection, StrokeStatus.WrongOrder, StrokeStatus.ShapeMismatch];

    public async Task<SampleProgressDto> GetProgressAsync(string writer)
    {
        writer = Normalize(writer);
        var written = (await samples.GetByWriterAsync(writer))
            .CountBy(s => (s.Char, s.Expected))
            .ToDictionary();

        var plan = Plan(writer).ToList();
        var left = plan
            .Where(p => written.GetValueOrDefault((p.Task.Character, p.Task.Expected)) <= p.Round)
            .ToList();
        return new SampleProgressDto(left.FirstOrDefault().Task, plan.Count - left.Count, plan.Count);
    }

    public async Task<SampleProgressDto?> SaveAsync(
        string writer,
        string character,
        StrokeStatus expected,
        int? targetStroke,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        InputDevice device)
    {
        writer = Normalize(writer);
        var progress = await GetProgressAsync(writer);
        if (progress.Next is not { } task
            || (task.Character, task.Expected, task.TargetStroke) != (character, expected, targetStroke))
            return progress;

        if (strokes.Count != task.Strokes.Count)
            return null;

        samples.Add(new StrokeSample
        {
            Writer = writer,
            Char = character,
            Expected = expected,
            TargetStroke = targetStroke,
            InputDevice = device,
            RawStrokes = strokes.Select(s => s.ToEntities()).ToList(),
            CreatedAt = time.GetUtcNow(),
        });
        await unitOfWork.SaveChangesAsync();
        return await GetProgressAsync(writer);
    }

    private static string Normalize(string writer) => writer.Trim().ToUpperInvariant();

    /// <summary>Every task of a writer in order. The same writer always gets the same plan.</summary>
    private IEnumerable<(int Round, SampleTaskDto Task)> Plan(string writer)
    {
        var letters = lessons.GetAll().SelectMany(l => l.Letters).Take(LetterCount).ToList();

        // Spreads the deliberate mistakes over different strokes for different writers.
        var offset = writer.Sum(c => c);

        for (var round = 0; round < Rounds; round++)
        {
            for (var i = 0; i < letters.Count; i++)
            {
                var character = characters.Find(letters[i].Text)
                    ?? throw new InvalidOperationException($"Lesson letter '{letters[i].Text}' has no stroke data.");

                foreach (var expected in Categories)
                {
                    // Trading places takes two strokes, so the last one cannot be the target.
                    var choices = expected == StrokeStatus.WrongOrder ? character.StrokeCount - 1 : character.StrokeCount;
                    if (choices == 0)
                        continue;

                    int? target = expected == StrokeStatus.Correct ? null : (offset + i + round) % choices;
                    yield return (round, new SampleTaskDto(
                        character.Char,
                        letters[i].Sound,
                        character.Strokes.Select(s => s.ToDtos()).ToList(),
                        expected,
                        target,
                        Instruction(expected, target + 1, character.StrokeCount)));
                }
            }
        }
    }

    private static string Instruction(StrokeStatus expected, int? n, int strokeCount)
    {
        var others = strokeCount > 1 ? " Goresan lainnya tetap benar." : "";
        return expected switch
        {
            StrokeStatus.Correct => "Tulis seperti biasa, dengan urutan dan arah yang benar.",
            StrokeStatus.ReversedDirection =>
                $"Sengaja balik arah goresan ke-{n}: mulai dari ujungnya, berakhir di titik awalnya.{others}",
            StrokeStatus.WrongOrder =>
                $"Sengaja tukar urutannya: tulis goresan ke-{n + 1} dulu, baru goresan ke-{n}. Bentuk dan arahnya tetap benar.",
            StrokeStatus.ShapeMismatch =>
                $"Sengaja salahkan goresan ke-{n}: buat bentuk, panjang, atau letaknya jelas melenceng.{others}",
            _ => throw new ArgumentOutOfRangeException(nameof(expected)),
        };
    }
}
