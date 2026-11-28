# Tests

Console test projects. None of them is a `dotnet test` project: each one is an exe that
prints its results and sets the exit code.

| Project | Command | What it checks |
| --- | --- | --- |
| `Regression` | `dotnet run --project tests/Regression` | Replay header, encryption checksums, analyzer rules, Japanese localization (17 checks, prints `N passed, M failed`, exit code 1 on failure). |
| `ReplayCleanupTests` | `dotnet run --project tests/ReplayCleanupTests` | Automatic replay cleanup safety: which replays may be deleted and which must be kept. |
| `ReplaySnapshot` | `dotnet run --project tests/ReplaySnapshot -- --replays <folder>` | Analyzer regressions against real replays (see below). No replay, no check: without `--replays` or `CHESTCOUNTER_REPLAYS` it prints a note and exits 0. |

The whole solution (app, vendored libraries under `lib/` and these tests) builds with:

```
dotnet build ChestCounter.slnx -c Release
```

## ReplaySnapshot

Real replays contain player names, so they can never be committed. This project analyzes them
exactly like the app does (`ReplayAnalyzer.Analyze`, same 3 minute per-file timeout) and stores a
compact summary per replay: chest count, chests by kind, destroyed chests, ammo boxes, treasure
finds (name, source, rounded time), team chests, placement and analyzer version.

```
dotnet run --project tests/ReplaySnapshot -- --replays "C:\path\to\Demos"
```

The first run writes `<folder>/chestcounter-snapshot.json`. Later runs compare against it, print a
field-by-field diff per replay and exit 1 on any difference. Replays absent from the snapshot are
printed as `NEW` and are not a failure. After checking an intended change of the analyzer, rewrite
the snapshot with `--update`. `--snapshot <file>` keeps the snapshot somewhere else (the replays
themselves are only ever read).

## Privacy rule

Never commit replays (`*.replay`, already in `.gitignore`), snapshots (`chestcounter-snapshot.json`)
or anything derived from them: they contain player names, settings and match history. Treat the
replays on a machine as private, read-only data: do not copy or move them either.
