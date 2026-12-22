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

## Configuration

| Key | Purpose | Where |
| --- | --- | --- |
| `ConnectionStrings:Default` | PostgreSQL connection string | user-secrets, or the environment variable `ConnectionStrings__Default` on a server |
| `SampleCollection:Enabled` | Turns on the `/samples` page for testers | on in `appsettings.Development.json`; leave it off on a server |
| `Reviews` | Spaced repetition: FSRS weights, session size, "easy" times | `appsettings.json` |
| `StrokeGrading` | Grading thresholds | `appsettings.json` |

## Third-party data

Stroke data comes from [KanjiVG](https://kanjivg.tagaini.net), copyright (C) 2009/2010/2011 Ulrich Apel, under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Data derived from it is under the same licence.

The beginner kanji, their example words and readings come from [JMdict](https://www.edrdg.org/wiki/index.php/JMdict-EDICT_Dictionary_Project) and [KANJIDIC2](https://www.edrdg.org/wiki/index.php/KANJIDIC_Project), property of the [Electronic Dictionary Research and Development Group](https://www.edrdg.org/) and used in conformance with its [licence](https://www.edrdg.org/edrdg/licence.html) (CC BY-SA 4.0), through [jmdict-simplified](https://github.com/scriptin/jmdict-simplified). Furigana comes from [JmdictFurigana](https://github.com/Doublevil/JmdictFurigana). The Indonesian meanings are our own drafts, under the same licence.
