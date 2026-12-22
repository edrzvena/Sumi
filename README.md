# Sumi (墨)

A web app that teaches Indonesian speakers to write Japanese from zero. Every stroke is graded on its order, direction and shape. The interface is in Indonesian; the code is in English.

## Run it locally

You need the .NET 10 SDK and Docker.

1. Create the PostgreSQL database. Replace `PASSWORD` with one of your own.

   ```bash
   docker run --name sumi-postgres -e POSTGRES_USER=sumi -e POSTGRES_PASSWORD=PASSWORD -e POSTGRES_DB=sumi \
     -p 127.0.0.1:5433:5432 -v sumi-postgres:/var/lib/postgresql -d postgres:18
   ```

2. Keep the connection string in user-secrets, not in `appsettings.json`.

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" \
     "Host=localhost;Port=5433;Database=sumi;Username=sumi;Password=PASSWORD" --project src/Sumi.Web
   ```

3. Create the tables. Repeat this whenever there is a new migration.

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/Sumi.Infrastructure --startup-project src/Sumi.Web
   ```

4. Start the app and open http://localhost:5296.

   ```bash
   dotnet run --project src/Sumi.Web --launch-profile http
   ```

After restarting the computer, bring the database back with `docker start sumi-postgres`.

## Tests

```bash
dotnet test
node --test tests/Sumi.Web.Js/*.test.mjs   # needs Node.js 22 or later
```

The tests do not need the database.

## Tune the grading

1. Have at least three people write samples at `/samples`, each with their own code. Codes starting with `BOT-` are for scripts; steps 2 and 4 ignore them. To let phones on the same Wi-Fi open the page, start the app with:

   ```bash
   dotnet run --project src/Sumi.Web --launch-profile http --urls http://0.0.0.0:5296
   ```

   On macOS, if phones cannot connect, set `Sumi.Web` to allow incoming connections under System Settings > Network > Firewall > Options.

2. Measure the current thresholds against those samples:

   ```bash
   dotnet run --project tools/Sumi.DataPipeline -- evaluate
   ```

3. Adjust `StrokeGrading` in `src/Sumi.Web/appsettings.json` and measure again.
4. Save the samples as a test fixture, so `dotnet test` grades them from then on:

   ```bash
   dotnet run --project tools/Sumi.DataPipeline -- export tests/Sumi.Tests/Fixtures/Samples/hiragana.jsonl
   ```

## Update the dictionary

The licence of the dictionary data asks for an update every month.

1. Put these files, unpacked where needed, in one folder: `jmdict-eng-common`, `kanjidic2-en`, `kanjidic2-all`, `radkfile` and `kradfile` from [jmdict-simplified](https://github.com/scriptin/jmdict-simplified/releases), `JmdictFurigana.json` from [JmdictFurigana](https://github.com/Doublevil/JmdictFurigana/releases), and [`JMdict_e.gz`](http://ftp.edrdg.org/pub/Nihongo/JMdict_e.gz), still compressed. Add two folders to it:
   - `levels` with `n1.csv` to `n5.csv` from [yomitan-jlpt-vocab](https://github.com/stephenmk/yomitan-jlpt-vocab) (`original_data`) and `kanji.json` from [kanji-data](https://github.com/davidluzgouveia/kanji-data);
   - `talpco` with `data_jpn.txt` and `data_ind.txt` from [TALPCo](https://github.com/matbahasa/TALPCo).
2. Clone [KanjiVG](https://github.com/KanjiVG/kanjivg).
3. Rebuild the data files, in this order:

   ```bash
   dotnet run --project tools/Sumi.DataPipeline -- dictionary <kanjivg>/kanji <folder> src/Sumi.Infrastructure/Data/Seed
   dotnet run --project tools/Sumi.DataPipeline -- kanji <kanjivg>/kanji <folder> src/Sumi.Infrastructure/Data/Seed
   dotnet run --project tools/Sumi.DataPipeline -- vocabulary <folder> src/Sumi.Infrastructure/Data/Seed
   ```

Indonesian meanings live in `tools/Sumi.DataPipeline`: `kanji-meanings.txt` and `kanji-selection.txt` for kanji, `vocabulary-selection.txt` for the N5 and N4 words and their topics.

## Configuration

| Key | Purpose | Where |
| --- | --- | --- |
| `ConnectionStrings:Default` | PostgreSQL connection string | user-secrets, or the environment variable `ConnectionStrings__Default` on a server |
| `SampleCollection:Enabled` | Turns on the `/samples` page for testers | on in `appsettings.Development.json`; leave it off on a server |
| `Reviews` | Spaced repetition: FSRS weights, session size, "easy" times | `appsettings.json` |
| `StrokeGrading` | Grading thresholds | `appsettings.json` |

## Third-party data

Stroke data comes from [KanjiVG](https://kanjivg.tagaini.net), copyright (C) 2009/2010/2011 Ulrich Apel, under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Data derived from it is under the same licence.

The dictionary, the beginner kanji, their example words and readings come from [JMdict](https://www.edrdg.org/wiki/index.php/JMdict-EDICT_Dictionary_Project) and [KANJIDIC2](https://www.edrdg.org/wiki/index.php/KANJIDIC_Project), property of the [Electronic Dictionary Research and Development Group](https://www.edrdg.org/) and used in conformance with its [licence](https://www.edrdg.org/edrdg/licence.html) (CC BY-SA 4.0), as are the parts of kanji from [RADKFILE and KRADFILE](https://www.edrdg.org/krad/kradinf.html), through [jmdict-simplified](https://github.com/scriptin/jmdict-simplified). Furigana comes from [JmdictFurigana](https://github.com/Doublevil/JmdictFurigana). The Indonesian meanings are our own drafts, under the same licence.

The JLPT levels are unofficial estimates by [Jonathan Waller](http://www.tanos.co.uk/jlpt/) (CC BY), through [yomitan-jlpt-vocab](https://github.com/stephenmk/yomitan-jlpt-vocab) (CC BY-SA 4.0) and [kanji-data](https://github.com/davidluzgouveia/kanji-data) (MIT). Example sentences and their Indonesian translations come from [TALPCo](https://github.com/matbahasa/TALPCo) ([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)): Hiroki Nomoto, Kenji Okano, David Moeljadi and Hideo Sawada, 2018, "TUFS Asian Language Parallel Corpus (TALPCo)", _Proceedings of the Twenty-Fourth Annual Meeting of the Association for Natural Language Processing_, 436-439. The furigana above them was added with MeCab.
