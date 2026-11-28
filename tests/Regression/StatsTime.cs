using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// The two statistics that read the matches in time order: the treasure dry streak (chests between two treasures) and
/// the weekday x hour grid. Synthetic matches with fixed UTC dates, read in UTC so that the days and the hours do not
/// depend on the time zone or the clock setting of the PC running the tests.
/// </summary>
public static class StatsTime
{
    public static void Run()
    {
        var code = L.Code;
        var utc = L.UtcTimes;
        var clock = L.ClockFormat;
        try
        {
            L.Set("en");
            L.UtcTimes = true;
            L.ClockFormat = "24"; // hour labels and tooltips in 24-hour time

            DryStreak();
            NoTreasure();
            Heatmap();
        }
        finally
        {
            L.ClockFormat = clock;
            L.UtcTimes = utc;
            L.Set(code);
        }
    }

    /// <summary>Chests before and after each treasure, with and without a time on the treasure.</summary>
    private static void DryStreak()
    {
        // Oldest first; the report gets them newest first, as below.
        var matches = new[]
        {
            Match("2026-11-01T10:00:00Z", 3),                    // 3 chests, no treasure
            Match("2026-11-02T10:00:00Z", 5, treasureAt: 25),    // 2 chests before the treasure, 3 after
            Match("2026-11-03T10:00:00Z", 2),                    // the streak runs on: 5 before the next treasure
            Match("2026-11-04T10:00:00Z", 4, timeKnown: false), // order unknown: the streak stops here
            Match("2026-11-05T10:00:00Z", 4),                    // what is left of the current streak
        }.OrderByDescending(m => m.MatchStartUtc).ToList();

        var html = Visible(ReportStats.Html(matches, new Config(), new DateTime(2026, 11, 6, 8, 0, 0, DateTimeKind.Utc)));
        var section = Section(html);
        var tiles = Tiles(section);
        Assert(tiles.GetValueOrDefault("Chests since your last treasure") == "4", "dry streak: chests since the last treasure");
        Assert(tiles.GetValueOrDefault("Longest dry streak") == "5", "dry streak: longest streak");
        Assert(section.Contains("4 Nov · Solo"), "dry streak: the day of the last treasure");
        // 18 chests for 2 treasures, as the header tile writes it ("1 every N chests").
        Assert(section.Contains("On average, one treasure every 9 chests"), "dry streak: chests per treasure: " + section);
        Assert(section.Contains("2 treasures"), "dry streak: number of treasures");

        // A treasure of the newest match with a known time: only the chests after it count.
        var last = new[] { Match("2026-11-01T10:00:00Z", 3, treasureAt: 15) };
        var after = Section(Visible(ReportStats.Html(last, new Config(), DateTime.UtcNow)));
        Assert(Tiles(after).GetValueOrDefault("Chests since your last treasure") == "2", "dry streak: chests after the last treasure");
        // The chest opened before that only treasure is a streak too (a fragment, like the current one).
        Assert(Tiles(after).GetValueOrDefault("Longest dry streak") == "1", "dry streak: longest streak of a single treasure");
        Assert(after.Contains("On average, one treasure every 3 chests"), "dry streak: chests per treasure of a single one");
    }

    /// <summary>No treasure: one line while chests were opened, nothing at all without any.</summary>
    private static void NoTreasure()
    {
        var chests = new[] { Match("2026-11-01T10:00:00Z", 2), Match("2026-11-02T10:00:00Z", 1) }
            .OrderByDescending(m => m.MatchStartUtc).ToList();
        var html = Visible(ReportStats.Html(chests, new Config(), DateTime.UtcNow));
        var section = Section(html);
        Assert(section.Contains("No treasure yet in these matches: 3 chests so far"), "dry streak: the line without a treasure: " + section);
        Assert(!section.Contains("class=\"tile\""), "dry streak: no figure without a treasure");
        Assert(!html.Contains("id=\"s-heatmap\""), "heatmap: hidden under 10 matches");

        // Nothing opened either: the section says nothing.
        var empty = new[] { Match("2026-11-01T10:00:00Z", 0) }.OrderByDescending(m => m.MatchStartUtc).ToList();
        Assert(!ReportStats.Html(empty, new Config(), DateTime.UtcNow).Contains("id=\"s-drystreak\""), "dry streak: hidden without treasure and without chests");
    }

    /// <summary>The grid: where a match lands, what it averages, and the best weekday and window on 3 matches at least.</summary>
    private static void Heatmap()
    {
        var matches = new List<MatchRecord>();
        // Monday 21:00, 22:00 and 23:00 UTC: 3 matches, 8 chests per match (the best weekday and 3-hour window).
        matches.Add(Match("2026-11-02T21:10:00Z", 6));
        matches.Add(Match("2026-11-02T22:10:00Z", 6));
        matches.Add(Match("2026-11-02T23:10:00Z", 12));
        // Tuesday 09:00 UTC: 3 matches, 3 chests per match.
        matches.Add(Match("2026-11-03T09:05:00Z", 3));
        matches.Add(Match("2026-11-03T09:15:00Z", 3));
        matches.Add(Match("2026-11-03T09:25:00Z", 3));
        // Wednesday 12:00 UTC: 6 matches, 1 chest per match.
        for (var i = 0; i < 6; i++)
        {
            matches.Add(Match($"2026-11-04T12:{10 + i}:00Z", 1));
        }

        var html = Visible(ReportStats.Html(matches.OrderByDescending(m => m.MatchStartUtc).ToList(), new Config(), DateTime.UtcNow));
        var cells = Cells(html);
        Assert(cells.Count == 5, "heatmap: one cell per occupied slot, got " + cells.Count);
        // Monday is the first row (0), Tuesday the second (1).
        Same(cells.GetValueOrDefault((0, 21)), "Mon 21:00–22:00 · 1 match · 6.0 chests per match", "heatmap: Monday 21:00");
        Same(cells.GetValueOrDefault((0, 23)), "Mon 23:00–00:00 · 1 match · 12.0 chests per match", "heatmap: Monday 23:00");
        Same(cells.GetValueOrDefault((1, 9)), "Tue 09:00–10:00 · 3 matches · 3.0 chests per match", "heatmap: Tuesday 09:00");
        Same(cells.GetValueOrDefault((2, 12)), "Wed 12:00–13:00 · 6 matches · 1.0 chests per match", "heatmap: Wednesday 12:00");
        // The axis: Monday first, one column per hour, a label every 3 hours.
        Assert(html.Contains("<div class=\"hmd\">Mon</div>") && html.Contains("<div class=\"hmd\">Sun</div>"), "heatmap: the weekday rows");
        Assert(html.Contains("<span class=\"h6\">00</span>") && html.Contains("<span class=\"h3\">21</span>"), "heatmap: the hour labels");
        Assert(Regex.Matches(html, "<div class=\"hmc none\"></div>").Count == 163, "heatmap: 168 slots, 5 of them filled");
        // The line below the grid: read decoded, the page escapes the middle dots of the text.
        var best = Lines(html);
        Same(best, "<span>Best weekday: Mon · 8.0 chests per match</span><span>Best 3-hour window: Mon 21:00–00:00 · 8.0 chests per match</span>", "heatmap: the best lines");

        // 9 matches: not enough to say anything.
        var few = matches.Take(9).OrderByDescending(m => m.MatchStartUtc).ToList();
        Assert(!ReportStats.Html(few, new Config(), DateTime.UtcNow).Contains("id=\"s-heatmap\""), "heatmap: hidden under 10 matches");
    }

    private static void Assert(bool value, string message)
    {
        if (!value)
        {
            throw new Exception(message);
        }
    }

    /// <summary>
    /// A match of the tests: <paramref name="chests"/> chests, 10 s apart, and a treasure at <paramref name="treasureAt"/>
    /// seconds, or no treasure at all. <paramref name="timeKnown"/> false: a treasure whose time is unknown.
    /// </summary>
    private static MatchRecord Match(string utc, int chests, float? treasureAt = null, bool timeKnown = true)
    {
        var match = new MatchRecord
        {
            PlayerName = "stats-player",
            SessionId = "time" + utc,
            MatchStartUtc = DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal),
            Playlist = "Playlist_DefaultSolo",
            ChestsOpened = chests,
            AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
        };
        for (var i = 0; i < chests; i++)
        {
            match.Chests.Add(new ChestRecord { TimeSeconds = 10 * (i + 1), Kind = "Coffre" });
        }
        if (treasureAt != null || !timeKnown)
        {
            match.TreasureFinds.Add(new TreasureFind { Item = "Trésor", ObtainedAtSeconds = timeKnown ? treasureAt : null, FromGoldenChest = true });
        }
        return match;
    }

    /// <summary>The figures of the dry-streak tiles, by their label.</summary>
    private static Dictionary<string, string> Tiles(string section) => Regex
        .Matches(section, "<div class=\"tile\"><div class=\"v num\">([^<]*)</div><div class=\"l\">([^<]*)</div>")
        .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);

    /// <summary>The filled cells of the grid, by (weekday, hour) with Monday = 0, as their tooltip reads.</summary>
    private static Dictionary<(int, int), string> Cells(string html) => Regex
        .Matches(html, "<div class=\"hmc\" data-wd=\"(\\d)\" data-h=\"(\\d+)\"[^>]*title=\"([^\"]*)\"")
        .ToDictionary(m => (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)), m => System.Net.WebUtility.HtmlDecode(m.Groups[3].Value));

    /// <summary>The visible version of the statistics: everything before the templates of the filter variants.</summary>
    private static string Visible(string html)
    {
        var end = html.IndexOf("<template", StringComparison.Ordinal);
        return end < 0 ? html : html[..end];
    }

    /// <summary>The dry-streak section only (the records share the "tile" markup).</summary>
    private static string Section(string html) => Between(html, "id=\"s-drystreak\">", "</section>");

    /// <summary>The best-weekday line of the grid, for the messages of the failing checks.</summary>
    private static string Lines(string html) => Between(html, "<div class=\"hml\">", "</div>");

    private static string Between(string text, string start, string end)
    {
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert(from >= 0, "missing " + start);
        from += start.Length;
        return System.Net.WebUtility.HtmlDecode(text[from..text.IndexOf(end, from, StringComparison.Ordinal)]);
    }

    private static void Same(string? found, string expected, string what) =>
        Assert(found == expected, $"{what}: [{found}], expected [{expected}]");
}
