using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Core.Services;

/// <summary>Measures the grader against samples whose right verdict is known in advance.</summary>
public sealed class GradingEvaluator(ICharacterRepository characters, StrokeGrader grader)
{
    public GradingReport Evaluate(IEnumerable<StrokeSample> samples, Strictness strictness)
    {
        var counts = new Dictionary<(StrokeStatus, StrokeStatus), int>();
        var correctScores = new List<StrokeScores>();

        foreach (var sample in samples)
        {
            var character = characters.Find(sample.Char)
                ?? throw new InvalidOperationException($"Sample {sample.Id} is for unknown character '{sample.Char}'.");
            var result = grader.GradeCharacter(character, sample.RawStrokes, strictness, sample.InputDevice);

            for (var i = 0; i < result.Strokes.Count; i++)
            {
                var expected = ExpectedStatus(sample, i);
                var key = (expected, result.Strokes[i].Status);
                counts[key] = counts.GetValueOrDefault(key) + 1;

                if (expected == StrokeStatus.Correct && i < character.StrokeCount)
                    correctScores.Add(grader.Compare(sample.RawStrokes[i], character.Strokes[i]));
            }
        }

        return new GradingReport(counts, correctScores);
    }

    private static StrokeStatus ExpectedStatus(StrokeSample sample, int stroke)
    {
        var isWrong = stroke == sample.TargetStroke
            // Swapped strokes are both out of order.
            || (sample.Expected == StrokeStatus.WrongOrder && stroke == sample.TargetStroke + 1);
        return isWrong ? sample.Expected : StrokeStatus.Correct;
    }
}
