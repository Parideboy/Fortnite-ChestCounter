using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// The "Looting pace", "Chests and placement" and "Opened or destroyed" sections of the statistics (ReportStats):
/// synthetic matches with fixed UTC dates, so the days and the weeks do not depend on the time zone of the PC.
/// </summary>
public static class StatsPace
{
    public static void Run()
    {
        var code = L.Code;
        var utc = L.UtcTimes;
        try
        {
            L.Set("en");
            L.UtcTimes = true; // days in UTC: deterministic

            Pace();
            Placement();
            Destroyed();
        }
        finally
        {
            L.UtcTimes = utc;
            L.Set(code);
        }
    }

    /// <summary>Chests per minute, first chest and the average curve, then the section hidden on too few matches.</summary>
    private static void Pace()
    {
        // Four matches with chests (the fifth has none but still counts in the chests per minute), newest first:
        // 6 chests over 12.5 minutes, first chests at 30, 60, 150 and 45 s (1:11 on average).
        var matches = NewestFirst(
            Match("2026-11-05T10:00:00Z", 120, chests: new[] { 30f, 90f }),
            Match("2026-11-05T11:00:00Z", 180, chests: new[] { 60f }),
            Match("2026-11-05T12:00:00Z", 240, chests: new[] { 150f, 210f }),
            Match("2026-11-05T13:00:00Z", 90, chests: new[] { 45f }),
            Match("2026-11-05T14:00:00Z", 120));

        var html = Html(matches);
        Assert(html.Contains("Looting pace"), "pace: section missing");
        var chart = Between(html, "<div class=\"card chart\" id=\"c-stats-pace\">", "</section>");
        var tiles = Tiles(html);
        Assert(tiles.GetValueOrDefault("Chests per minute") == "0.48", "pace: chests per minute");
        Assert(tiles.GetValueOrDefault("First chest") == "1:11", "pace: first chest");
        Assert(html.Contains("after the start of the match"), "pace: the first chest's time base");

        // 90th percentile of the lengths (90, 120, 120, 180, 240) is 240 s: 4 bars of one minute.
        // Cumulative chests per bucket, averaged over the 4 matches with chests: 0.75, 1.0, 1.25, 1.5.
        var heights = Heights(chart);
        Assert(heights.SequenceEqual(new[] { 50, 67, 83, 100 }), "pace: curve bars [" + string.Join(", ", heights) + "]");
        var tips = System.Net.WebUtility.HtmlDecode(chart);
        Assert(tips.Contains("0–1 min · 0.8 chests"), "pace: first bucket tooltip");
        Assert(tips.Contains("3–4 min · 1.5 chests"), "pace: last bucket tooltip");
        Assert(chart.Contains("0 min") && chart.Contains("4 min"), "pace: axis");

        // Two matches with chest times: not enough to draw a pace.
        var few = NewestFirst(Match("2026-11-05T10:00:00Z", 120, chests: new[] { 30f }),
            Match("2026-11-05T11:00:00Z", 180, chests: new[] { 60f }));
        Assert(!Html(few).Contains("Looting pace"), "pace: must hide on fewer than 3 matches with chest times");
    }

    /// <summary>The chests buckets, their averages, the trend sentence, its absence and the hidden section.</summary>
    private static void Placement()
    {
        // 6 placed matches: 0–5 chests (40th, 30th, 50th), 6–10 (10th, 20th), 11–20 (1st, a win).
        var matches = NewestFirst(
            Match("2026-11-05T10:00:00Z", 300, placement: 40, eliminations: 1, chests: Times(2)),
            Match("2026-11-05T11:00:00Z", 300, placement: 30, eliminations: null, chests: Times(4)),
            Match("2026-11-05T12:00:00Z", 300, placement: 50, eliminations: 3, chests: Times(5)),
            Match("2026-11-05T13:00:00Z", 300, placement: 10, eliminations: null, chests: Times(7)),
            Match("2026-11-05T14:00:00Z", 300, placement: 20, eliminations: null, chests: Times(9)),
            Match("2026-11-05T15:00:00Z", 300, placement: 1, eliminations: 4, chests: Times(12)));

        var html = Html(matches);
        Assert(html.Contains("Chests and placement"), "placement: section missing");
        var rows = Rows(html);
        Assert(rows.Count == 3, "placement: only the buckets with matches");
        Same(rows[0], new[] { "0–5", "3", "40.0", "0.0%", "2.0" }, "placement: 0–5 chests");
        Same(rows[1], new[] { "6–10", "2", "15.0", "0.0%", "—" }, "placement: 6–10 chests, no elimination count");
        Same(rows[2], new[] { "11–20", "1", "1.0", "100.0%", "4.0" }, "placement: 11–20 chests, the win");
        Assert(System.Net.WebUtility.HtmlDecode(html).Contains("Matches with 11–20 chests finish in position 1 on average, vs 40 with 0–5."),
            "placement: the trend sentence is missing");

        // Same placements everywhere: no trend, so no sentence.
        var flat = NewestFirst(
            Match("2026-11-05T10:00:00Z", 300, placement: 10, chests: Times(2)),
            Match("2026-11-05T11:00:00Z", 300, placement: 10, chests: Times(8)),
            Match("2026-11-05T12:00:00Z", 300, placement: 10, chests: Times(12)),
            Match("2026-11-05T13:00:00Z", 300, placement: 10, chests: Times(25)),
            Match("2026-11-05T14:00:00Z", 300, placement: 10, chests: Times(3)));
        Assert(!Html(flat).Contains("finish"), "placement: no trend sentence without a trend");

        // Four placed matches: not enough to compare the buckets.
        var few = NewestFirst(
            Match("2026-11-05T10:00:00Z", 300, placement: 40, chests: Times(2)),
            Match("2026-11-05T11:00:00Z", 300, placement: 30, chests: Times(4)),
            Match("2026-11-05T12:00:00Z", 300, placement: 20, chests: Times(7)),
            Match("2026-11-05T13:00:00Z", 300, placement: 10, chests: Times(12)));
        Assert(!Html(few).Contains("Chests and placement"), "placement: must hide on fewer than 5 placed matches");
    }

    /// <summary>The destroyed share, its weekly bars (Monday first, the last 12) and the hidden section.</summary>
    private static void Destroyed()
    {
        // Weeds of the shown time zone: 2–8 Nov (4 chests, 2 destroyed), 9–15 Nov (3 opened),
        // 19–25 Oct (2 chests, 1 destroyed). 3 of 9 chests destroyed: 33.3%.
        var matches = NewestFirst(
            Match("2026-11-05T10:00:00Z", 300, chests: new[] { 30f, 60f, 90f }, destroyed: new[] { 0, 1 }),
            Match("2026-11-06T10:00:00Z", 300, chests: new[] { 30f }),
            Match("2026-11-10T10:00:00Z", 300, chests: new[] { 30f, 60f, 90f }),
            Match("2026-10-20T10:00:00Z", 300, chests: new[] { 30f, 60f }, destroyed: new[] { 1 }));

        var html = Html(matches);
        Assert(html.Contains("Opened or destroyed"), "destroyed: section missing");
        var chart = Between(html, "<div class=\"card chart\" id=\"c-stats-destroyed\">", "</section>");
        var tiles = Tiles(html);
        Assert(tiles.GetValueOrDefault("Destroyed share") == "33.3%", "destroyed: share");
        Assert(tiles.GetValueOrDefault("Opened") == "6", "destroyed: opened");
        Assert(tiles.GetValueOrDefault("Destroyed") == "3", "destroyed: destroyed");

        // One bar per week, in date order: 50% (19 Oct), 50% (2 Nov), 0% (9 Nov).
        Assert(Heights(chart).SequenceEqual(new[] { 50, 50, 0 }), "destroyed: weekly bars");
        Assert(chart.Contains("bar zero"), "destroyed: a week without a destroyed chest");
        Assert(System.Net.WebUtility.HtmlDecode(chart).Contains("Week of 19 Oct · 1 of 2 destroyed"), "destroyed: first week tooltip");
        Assert(chart.Contains("19 Oct") && chart.Contains("9 Nov"), "destroyed: axis");

        // 13 weeks with chests: only the 12 most recent are drawn (the first week is left out).
        var longRun = NewestFirst(Enumerable.Range(0, 13)
            .Select(i => Match(new DateTime(2026, 8, 3, 10, 0, 0, DateTimeKind.Utc).AddDays(7 * i).ToString("O"), 300, chests: new[] { 30f }))
            .ToArray());
        var longChart = Between(Html(longRun), "<div class=\"card chart\" id=\"c-stats-destroyed\">", "</section>");
        Assert(Regex.Matches(longChart, "<div class=\"col\"").Count == 12, "destroyed: the last 12 weeks only");
        Assert(longChart.Contains("10 Aug") && !longChart.Contains("3 Aug"), "destroyed: the oldest week is left out");

        // No chest at all: nothing to show.
        Assert(!Html(NewestFirst(Match("2026-11-05T10:00:00Z", 300))).Contains("Opened or destroyed"),
            "destroyed: must hide when no chest has a destroyed flag");
    }

    private static void Assert(bool value, string message)
    {
        if (!value)
        {
            throw new Exception(message);
        }
    }

    private static MatchRecord Match(string utc, int duration, int? placement = null, int? eliminations = null,
        float[]? chests = null, int[]? destroyed = null) => new()
    {
        PlayerName = "pace-player",
        SessionId = "s-" + utc + "-" + duration,
        MatchStartUtc = DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal),
        Playlist = "Playlist_DefaultSolo",
        DurationSeconds = duration,
        Placement = placement,
        Eliminations = eliminations,
        ChestsOpened = chests?.Length ?? 0,
        Chests = (chests ?? Array.Empty<float>())
            .Select((t, i) => new ChestRecord { TimeSeconds = t, Kind = "chest", Destroyed = destroyed?.Contains(i) == true })
            .ToList(),
        AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
    };

    /// <summary>One chest every 10 s: only the count matters for the placement buckets.</summary>
    private static float[] Times(int count) => Enumerable.Range(1, count).Select(i => i * 10f).ToArray();

    private static List<MatchRecord> NewestFirst(params MatchRecord[] matches) =>
        matches.OrderByDescending(m => m.MatchStartUtc).ToList();

    private static string Html(List<MatchRecord> matches) =>
        ReportStats.Html(matches, new Config(), new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc));

    /// <summary>The figures of the tiles of a section: label -> figure.</summary>
    private static Dictionary<string, string> Tiles(string html) => Regex
        .Matches(Visible(html), "<div class=\"v num\">([^<]*)</div><div class=\"l\">([^<]*)</div>")
        .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);

    /// <summary>The heights of the bars of a chart, in order.</summary>
    private static List<int> Heights(string html) => Regex
        .Matches(html, "<div class=\"bar[^\"]*\" style=\"height:(\\d+)%\"></div>")
        .Select(m => int.Parse(m.Groups[1].Value))
        .ToList();

    /// <summary>The cells of the rows of the chests/placement table.</summary>
    private static List<string[]> Rows(string html) => Regex
        .Matches(Between(html, "<table id=\"t-stats-placement\">", "</table>"), "<tr>(.*?)</tr>")
        .Select(r => Regex.Matches(r.Groups[1].Value, "<td[^>]*>([^<]*)</td>")
            .Select(c => System.Net.WebUtility.HtmlDecode(c.Groups[1].Value)).ToArray())
        .Where(cells => cells.Length > 0)
        .ToList();

    /// <summary>The visible version of the part: everything before the templates of the filter variants.</summary>
    private static string Visible(string html)
    {
        var end = html.IndexOf("<template", StringComparison.Ordinal);
        return end < 0 ? html : html[..end];
    }

    /// <summary>A part of the visible statistics, after a marker and up to an end marker.</summary>
    private static string Between(string html, string start, string end)
    {
        var text = Visible(html);
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert(from >= 0, "missing " + start);
        from += start.Length;
        return text[from..text.IndexOf(end, from, StringComparison.Ordinal)];
    }

    private static void Same(string[] found, string[] expected, string what)
    {
        Assert(found.SequenceEqual(expected), $"{what}: [{string.Join(" | ", found)}], expected [{string.Join(" | ", expected)}]");
    }
}
