using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// Writes every page and console output the counter produces, for each language, into one folder per language
/// (<c>--artifacts-all dir</c>): the point is to diff two runs (before/after a refactor) byte for byte.
/// Fixed data and settings; the only thing stripped is the "updated" time stamp of the report, which cannot be fixed.
/// </summary>
public static class Artifacts
{
    public static void Run(string root)
    {
        root = Path.GetFullPath(root);
        var culture = CultureInfo.CurrentCulture;
        var ui = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        L.UtcTimes = true;
        L.ClockFormat = "24";
        try
        {
            foreach (var lang in L.Codes)
            {
                L.Set(lang);
                var folder = Path.Combine(root, lang);
                var store = new Store(folder);
                var config = Sample(); // fresh copy of the settings
                var data = SampleData();
                config.Language = lang;
                config.DemosFolder = Path.Combine(folder, "Demos");
                config.ApplyTimeSettings();
                Directory.CreateDirectory(config.DemosFolder);
                store.SaveConfig(config);
                store.SaveData(data);

                // Report, CSV and the overlay page written by WriteAll.
                ReportWriter.Progress = null;
                ReportWriter.WriteAll(store, config, data);
                File.WriteAllText(store.ReportPath, Timestamp(File.ReadAllText(store.ReportPath)));

                // Both overlay styles, in each of the three states the overlay can be in.
                var view = Profiles.View(data, config);
                var live = data.Matches[0];
                var states = new (string Name, OverlayView View)[]
                {
                    ("idle", OverlayModel.Build(view, null, false, config.ShowSquadTotal)),
                    ("live", OverlayModel.Build(view, live, false, config.ShowSquadTotal)),
                    ("progress", OverlayModel.Build(view, null, true, config.ShowSquadTotal)),
                };
                foreach (var style in new[] { "hud", "classic" })
                {
                    ReportWriter.OverlayStyle = style;
                    foreach (var (name, state) in states)
                    {
                        File.WriteAllText(Path.Combine(folder, $"overlay-{style}-{name}.html"), ReportWriter.Overlay(state));
                    }
                }
                ReportWriter.OverlayStyle = config.OverlayStyle;

                // Page of the graphical interface, and its texts as the state sends them.
                var page = GuiPage.Html("preview-token");
                File.WriteAllText(Path.Combine(folder, "gui.html"), page);
                File.WriteAllText(Path.Combine(folder, "texts.json"),
                    JsonSerializer.Serialize(GuiPage.Texts(), new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    }) + "\n");

                // Console lines of a batch run (skipped and unreadable replays included).
                File.WriteAllText(Path.Combine(folder, "console.txt"), Console(store, config, data, view));

                // The folder itself appears in the settings, the history and the console: not part of the output.
                foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var text = File.ReadAllText(file);
                    var anonymous = text.Replace(root, "<ARTIFACTS>").Replace(root.Replace("\\", "\\\\"), "<ARTIFACTS>")
                        .Replace(root.Replace('\\', '/'), "<ARTIFACTS>");
                    if (anonymous != text) File.WriteAllText(file, anonymous);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = ui;
            ReportWriter.OverlayStyle = "hud";
        }
    }

    /// <summary>
    /// What depends on when the run happened: the "updated" line of the report, and the chance projections ("0.049 % by
    /// the end of the week") whose many decimals move with the clock.
    /// </summary>
    private static string Timestamp(string html) => Regex.Replace(Regex.Replace(html,
        @"\d{1,2}/\d{1,2}/\d{4} (à|a las) \d{1,2}:\d{2}:\d{2}|\d{1,2} (\d{1,2}月|[A-Za-z]{3}) \d{4} at \d{1,2}:\d{2}:\d{2}",
        "TIMESTAMP"), @"\d+\.\d{3,} %", "PCT %");

    private static Config Sample() => new()
    {
        Language = "fr",
        Profile = "preview-player",
        DemosFolder = "",
        UpdateMode = "off",
        TimeZone = "utc",
        ClockFormat = "24",
        ShowOverlay = true,
        ShowSquadTotal = true,
        OverlayStyle = "hud",
        LiveUpdate = false,
    };

    private static TrackerData SampleData()
    {
        var data = new TrackerData
        {
            AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
            CreatedUtc = new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
        };
        static DateTime At(int day, int hour) => new(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

        var first = new MatchRecord
        {
            SessionId = "preview-1", ReplayFile = "preview1.replay", PlayerName = "Preview Player", EpicId = "preview-player",
            MatchStartUtc = At(8, 2), AnalyzedAtUtc = At(8, 3), DurationSeconds = 1200, Playlist = "Playlist_DefaultSolo",
            Placement = 3, TotalPlayers = 100, Eliminations = 5, ChestsOpened = 18, TeamChestsOpened = 4,
            AmmoBoxesOpened = 4, AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
        };
        first.Chests.Add(new ChestRecord { Kind = ChestKinds.Normal, TimeSeconds = 61, Blueprint = "Tiered_Chest" });
        first.Chests.Add(new ChestRecord { Kind = ChestKinds.Rare, TimeSeconds = 145, Destroyed = true, Blueprint = "RareChest" });
        first.Chests.Add(new ChestRecord { Kind = ChestKinds.Buried, TimeSeconds = 210, Blueprint = "BuriedChest" });
        first.Chests.Add(new ChestRecord { Kind = ChestKinds.PosterChest, TimeSeconds = 240, Blueprint = "PosterChest" });
        first.TreasureFinds.Add(new TreasureFind
        {
            Item = "Feu d'artifice doré", SourceKind = ChestKinds.Rare, ObtainedAtSeconds = 145,
            SourceCertain = true, TimeExact = true, FromGoldenChest = true,
        });
        first.TeamTreasureFinds.Add(new TreasureFind { Item = "Trésor", SourceKind = ChestKinds.Normal, ObtainedAtSeconds = 300 });
        first.TeamChests.Add(new TeamChestCount { Name = "Teammate One", Chests = 4, Destroyed = 1 });
        data.Matches.Add(first);

        var second = new MatchRecord
        {
            SessionId = "preview-2", ReplayFile = "preview2.replay", PlayerName = "Preview Player", EpicId = "preview-player",
            MatchStartUtc = At(9, 20), AnalyzedAtUtc = At(9, 21), DurationSeconds = 900, Playlist = "Playlist_DefaultDuo",
            Placement = 12, TotalPlayers = 98, Eliminations = 2, ChestsOpened = 7, AmmoBoxesOpened = 1,
            AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
        };
        second.Chests.Add(new ChestRecord { Kind = ChestKinds.Normal, TimeSeconds = 30, Blueprint = "Tiered_Chest" });
        data.Matches.Add(second);

        data.ManualChests["preview-player"] = 7;
        data.ManualHistory["preview-player"] = new List<ManualEntry>
        {
            new() { Id = "hand-1", Chests = 5, AddedUtc = At(1, 12), Kind = ManualEntry.Hand },
            new() { Id = "hand-2", Chests = 2, AddedUtc = At(2, 12), Kind = ManualEntry.Hand },
        };
        data.ProcessedFiles["preview3.replay|4096|133000000000000000"] = "skipped";
        return data;
    }

    /// <summary>The console summary of a batch, through the private method of <see cref="Tracker"/>.</summary>
    private static string Console(Store store, Config config, TrackerData data, TrackerData view)
    {
        var type = typeof(Tracker);
        var tracker = new Tracker(store, config, data);
        var outcomeType = type.GetNestedType("Outcome", BindingFlags.NonPublic)!;
        object Outcome(MatchRecord? match, bool updated, string? skipped, string? error) =>
            Activator.CreateInstance(outcomeType, match, updated, skipped, error)!;
        var outcomes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(outcomeType))!;
        outcomes.Add(Outcome(view.Matches[0], true, null, null));
        outcomes.Add(Outcome(null, false, "match already counted (same match, renamed file)", null));
        outcomes.Add(Outcome(null, false, null, "unreadable.replay : Padding is invalid and cannot be removed."));
        var summary = type.GetMethod("PrintBatchSummary", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var output = new StringWriter();
        var saved = System.Console.Out;
        System.Console.SetOut(output);
        try
        {
            summary.Invoke(tracker, new object[] { outcomes });
            var skip = type.GetMethod("MissingKeyMessage", BindingFlags.NonPublic | BindingFlags.Static)!;
            output.WriteLine(skip.Invoke(null, null));
        }
        finally
        {
            System.Console.SetOut(saved);
        }
        return output.ToString();
    }
}
