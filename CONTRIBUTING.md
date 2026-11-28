# Contributing

Thanks for helping. A few rules keep pull requests easy to review and quick to merge.

## Before you open a pull request

- **Start from the latest `main` and rebase before review.** The code moves fast. A pull request that was branched
  from an old `main` usually conflicts in several files, and gets stuck.
- **One topic per pull request.** For example, a fix for the treasure source and a new setting go in two pull requests.
- **Check that it builds and that the tests pass** (see below). CI runs the same commands.

## Where things go

- **Treasure hunt data goes in [`content/content.json`](content/content.json), never in the code.** This covers weeks,
  prizes and prize names, odds, Treasure Hours and notices. The counter downloads this file at startup, so a change
  there reaches every player without a new release. Read [`content/README.md`](content/README.md) first. In short,
  increase `revision` by 1, and remember that one invalid field makes the whole file be ignored.
- **Texts shown to players go in the translation files** (see [Translations](#translations)), never hard-coded.
- **`lib/` is vendored third-party code** (the replay reader). Change it only to fix the replay reader itself, and
  list each change in [`lib/PATCHES.md`](lib/PATCHES.md).
- **If you change what the analyzer finds** (chests, treasures, sources), increase `ReplayAnalyzer.CurrentVersion` so
  that existing replays are analyzed again, and add a short comment saying what the new version changes.

## Code layout

| Path | What it holds |
|---|---|
| `src/ChestCounter/Program*.cs` | Startup, main loop, replay folder watcher, updates, overlay control |
| `src/ChestCounter/GuiApi.cs`, `GuiState.cs`, `GuiPage.cs` | The window: actions it sends, state it receives, page HTML |
| `src/ChestCounter/ReportWriter.cs` | `report.html`, the OBS overlay page, `matches.csv` |
| `src/ChestCounter/Web/` | CSS and JavaScript of the window and the report (embedded in the exe) |
| `src/ChestCounter/ReplayAnalyzer.cs`, `Tracker.cs` | Reading the replays, and deciding what to count |
| `content/` | Treasure hunt data, downloaded at runtime |
| `tests/` | Test projects (see [`tests/README.md`](tests/README.md)) |

## Build and test

```
dotnet build ChestCounter.slnx
dotnet run --project tests/Regression
dotnet run --project tests/ReplayCleanupTests
```

If you change the analyzer, also run `tests/ReplaySnapshot` against your own replays, before and after your change
(see [`tests/README.md`](tests/README.md)). **Never commit replay files or snapshots.** They contain player names.

## Translations

Interface texts live in [`src/ChestCounter/Lang/`](src/ChestCounter/Lang/README.md), one JSON file per language
(`fr`, `en`, `es`, `ja`), and the code refers to them by key: `L.S("key")`, `L.F("key", args)` and `L.C(n, "key")`.

- **New text:** add the key to all of `fr.json`, `en.json` and `es.json` in the same pull request. Add `ja.json` if
  you can. A missing Japanese text falls back to English.
- **Changing a text:** change it in every language, or say in the pull request which languages still need an update.
- The `Translations` check in `tests/Regression` fails when French, English or Spanish lacks a key, when a key is
  unused, or when the `{0}` placeholders differ between languages. It lists the Japanese texts still missing.
- Many Japanese texts are machine-translated and need review by a native speaker. The list is in
  [`src/ChestCounter/Lang/README.md`](src/ChestCounter/Lang/README.md). Corrections are welcome.

## Style

- UTF-8 without BOM. Line endings are handled by `.gitattributes`. Follow `.editorconfig`.
- Comments and commit messages in English.
- Your settings and data folders hold real player data. For manual tests, use throwaway folders, for example
  `ChestCounter.exe --data <temp folder> --demos <temp folder with copied replays>`.
