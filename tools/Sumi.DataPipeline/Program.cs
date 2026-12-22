using Sumi.DataPipeline;

switch (args)
{
    case ["seed", var kanjiDir, var seedDir]:
        return await SeedCommand.RunAsync(kanjiDir, seedDir);

    case ["kanji", var kanjiDir, var datasetsDir, var seedDir]:
        return await KanjiCommand.RunAsync(kanjiDir, datasetsDir, seedDir);

    case ["dictionary", var kanjiDir, var datasetsDir, var seedDir]:
        return await DictionaryCommand.RunAsync(kanjiDir, datasetsDir, seedDir);

    case ["vocabulary", var datasetsDir, var seedDir]:
        return await VocabularyCommand.RunAsync(datasetsDir, seedDir);

    case ["evaluate"]:
        return await EvaluateCommand.RunAsync();

    case ["export", var outputPath]:
        return await ExportCommand.RunAsync(outputPath);

    default:
        Console.Error.WriteLine("""
            Usage, from the solution folder:

              dotnet run --project tools/Sumi.DataPipeline -- seed <kanjivg>/kanji src/Sumi.Infrastructure/Data/Seed
                  Rebuild the kana stroke data from KanjiVG.

              dotnet run --project tools/Sumi.DataPipeline -- dictionary <kanjivg>/kanji <datasets> src/Sumi.Infrastructure/Data/Seed
                  Rebuild the dictionary. The README lists what <datasets> has to hold.

              dotnet run --project tools/Sumi.DataPipeline -- kanji <kanjivg>/kanji <datasets> src/Sumi.Infrastructure/Data/Seed
                  Rebuild the kanji lessons from the dictionary, so rebuild that first.

              dotnet run --project tools/Sumi.DataPipeline -- vocabulary <datasets> src/Sumi.Infrastructure/Data/Seed
                  Rebuild the vocabulary lessons and their sentences.

              dotnet run --project tools/Sumi.DataPipeline -- evaluate
                  Measure the grading thresholds in appsettings.json against the collected samples.

              dotnet run --project tools/Sumi.DataPipeline -- export tests/Sumi.Tests/Fixtures/Samples/hiragana.jsonl
                  Save the collected samples as a test fixture.
            """);
        return 1;
}
