using Sumi.DataPipeline;

switch (args)
{
    case ["seed", var kanjiDir, var outputPath]:
        return await SeedCommand.RunAsync(kanjiDir, outputPath);

    case ["evaluate"]:
        return await EvaluateCommand.RunAsync();

    case ["export", var outputPath]:
        return await ExportCommand.RunAsync(outputPath);

    default:
        Console.Error.WriteLine("""
            Usage, from the solution folder:

              dotnet run --project tools/Sumi.DataPipeline -- seed <kanjivg>/kanji src/Sumi.Infrastructure/Data/Seed/hiragana.json
                  Rebuild the stroke data from KanjiVG.

              dotnet run --project tools/Sumi.DataPipeline -- evaluate
                  Measure the grading thresholds in appsettings.json against the collected samples.

              dotnet run --project tools/Sumi.DataPipeline -- export tests/Sumi.Tests/Fixtures/Samples/hiragana.jsonl
                  Save the collected samples as a test fixture.
            """);
        return 1;
}
