using Sumi.DataPipeline;

switch (args)
{
    case ["seed", var kanjiDir, var seedDir]:
        return await SeedCommand.RunAsync(kanjiDir, seedDir);

    case ["kanji", var kanjiDir, var datasetsDir, var seedDir]:
        return await KanjiCommand.RunAsync(kanjiDir, datasetsDir, seedDir);

    case ["dictionary", var kanjiDir, var datasetsDir, var seedDir]:
        return await DictionaryCommand.RunAsync(kanjiDir, datasetsDir, seedDir);

    case ["evaluate"]:
        return await EvaluateCommand.RunAsync();

    case ["export", var outputPath]:
        return await ExportCommand.RunAsync(outputPath);

    default:
        Console.Error.WriteLine("""
            Usage, from the solution folder:

              dotnet run --project tools/Sumi.DataPipeline -- seed <kanjivg>/kanji src/Sumi.Infrastructure/Data/Seed
                  Rebuild the kana stroke data from KanjiVG.

              dotnet run --project tools/Sumi.DataPipeline -- kanji <kanjivg>/kanji <datasets> src/Sumi.Infrastructure/Data/Seed
                  Rebuild the kanji lessons. <datasets> holds the unpacked jmdict-eng-common-*.json,
                  kanjidic2-en-*.json and JmdictFurigana.json.

              dotnet run --project tools/Sumi.DataPipeline -- dictionary <kanjivg>/kanji <datasets> src/Sumi.Infrastructure/Data/Seed
                  Rebuild the dictionary. <datasets> also holds kanjidic2-all-*.json, radkfile-*.json,
                  kradfile-*.json and JMdict_e.gz.

              dotnet run --project tools/Sumi.DataPipeline -- evaluate
                  Measure the grading thresholds in appsettings.json against the collected samples.

              dotnet run --project tools/Sumi.DataPipeline -- export tests/Sumi.Tests/Fixtures/Samples/hiragana.jsonl
                  Save the collected samples as a test fixture.
            """);
        return 1;
}
