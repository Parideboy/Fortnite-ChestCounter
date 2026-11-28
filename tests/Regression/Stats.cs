using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// The "Statistics" part of the report (ReportStats): the personal records, the per-mode table and the variants the
/// match filter shows. Built from a synthetic history with fixed dates: UTC times, so the days do not depend on the
/// time zone of the PC running the tests.
/// </summary>
public static class Stats
{
    public static void Run()
    {
        var code = L.Code;
        var utc = L.UtcTimes;
        try
        {
            L.Set("en");
            L.UtcTimes = true; // days in UTC: deterministic

            // Newest first, as the report passes them: 7 chests on 1 Nov (best match), 12 on 1 Nov (best day),
            // 5 in the Victory Royale of 1 Nov, and a Zero Build match without placement or elimination count.
            var matches = new[]
            {
                Match("2026-11-01T10:00:00Z", "Playlist_DefaultSolo", 5, 1, 3),
                Match("2026-11-01T12:00:00Z", "Playlist_DefaultSolo", 7, 5, 4),
                Match("2026-11-02T09:00:00Z", "Playlist_NoBuildBR_Duo", 3, 1, null),
                Match("2026-11-03T09:00:00Z", "Playlist_NoBuildBR_Duo", 4, null, null),
                Match("2026-11-04T09:00:00Z", "Playlist_DefaultSolo", 6, 2, 1),
            }.OrderByDescending(m => m.MatchStartUtc).ToList();

            var html = ReportStats.Html(matches, new Config(), new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc));
            var tiles = Tiles(html);
            Assert(tiles.GetValueOrDefault("Most chests in one match") == "7", "record: most chests in one match");
            Assert(html.Contains("1 Nov · Solo"), "record: the date and the mode of the record");
            Assert(tiles.GetValueOrDefault("Best day") == "12", "record: best day");
            Assert(html.Contains("1 Nov · 2 matches"), "record: the day and its number of matches");
            Assert(tiles.GetValueOrDefault("Most chests in a Victory Royale") == "5", "record: chests of the best Victory Royale");
            Assert(tiles.GetValueOrDefault("Victory Royales") == "2", "record: number of Victory Royales");
            Assert(tiles.GetValueOrDefault("Longest run of consecutive days") == "4", "record: longest run of days");
            Assert(tiles.GetValueOrDefault("Most eliminations in one match") == "4", "record: most eliminations");

            // Per-mode table: sorted by matches, averages skip the matches that do not have the number, and a number no
            // match of the mode has is a dash (not a 0).
            var rows = Rows(html);
            Assert(rows.Count == 2, "mode table: one row per mode");
            Same(rows[0], new[] { "Solo", "3", "6.0", "2.7", "33.3%", "2.7" }, "mode: Solo");
            Same(rows[1], new[] { "Zero Build · Duos", "2", "3.5", "1.0", "100.0%", "—" }, "mode: Zero Build · Duos");

            // Filter variants: the 1 and 3 newest matches are written, 5 and more are the "All" version.
            Assert(html.Contains("data-stats-n=\"1\"") && html.Contains("data-stats-n=\"3\""), "variants of the filter missing");
            foreach (var n in new[] { "5", "10", "20", "50" })
                Assert(!html.Contains("data-stats-n=\"" + n + "\""), "variant " + n + " holds the same matches as All");
            var last = Between(html, "<template data-stats-n=\"1\">", "</template>");
            Assert(Tiles(last).GetValueOrDefault("Most chests in one match") == "6", "variant 1 covers the newest match only");
            Assert(Tiles(last).GetValueOrDefault("Victory Royales") == "0", "variant 1 has no Victory Royale");

            // Nothing to show: the whole part is left out.
            Assert(ReportStats.Html(Array.Empty<MatchRecord>(), new Config(), DateTime.UtcNow).Length == 0, "empty history must hide the part");

            // In the report: the part, its templates and no unresolved placeholder.
            var data = new TrackerData { AnalyzerVersion = ReplayAnalyzer.CurrentVersion, Matches = matches };
            var report = ReportWriter.Report(new Config(), data, Array.Empty<Profile>());
            Assert(report.Contains("id=\"stats\"") && report.Contains("id=\"t-stats-modes\""), "report has no statistics part");
            Assert(report.Contains("<template data-stats-n=\"3\">"), "report has no statistics variant");
            Assert(!Regex.IsMatch(html, @"\{\d"), "unresolved placeholder in the statistics part");
            Assert(report.Contains(html), "the report does not hold the statistics part");
        }
        finally
        {
            L.UtcTimes = utc;
            L.Set(code);
        }
    }

    private static void Assert(bool value, string message)
    {
        if (!value)
        {
            throw new Exception(message);
        }
    }

    private static MatchRecord Match(string utc, string playlist, int chests, int? placement, int? eliminations) => new()
    {
        PlayerName = "stats-player",
        SessionId = playlist + utc,
        MatchStartUtc = DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal),
        Playlist = playlist,
        ChestsOpened = chests,
        Placement = placement,
        Eliminations = eliminations,
        AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
    };

    /// <summary>The record tiles of the version shown ("All"), not of a filter variant: label -> figure.</summary>
    private static Dictionary<string, string> Tiles(string html) => Regex
        .Matches(Visible(html), "<div class=\"tile\"><div class=\"v num\">([^<]*)</div><div class=\"l\">([^<]*)</div>")
        .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);

    /// <summary>The cells of the rows of the per-mode table.</summary>
    private static List<string[]> Rows(string html) => Regex
        .Matches(Between(Visible(html), "<table id=\"t-stats-modes\">", "</table>"), "<tr>(.*?)</tr>")
        .Select(r => Regex.Matches(r.Groups[1].Value, "<td[^>]*>([^<]*)</td>").Select(c => System.Net.WebUtility.HtmlDecode(c.Groups[1].Value)).ToArray())
        .Where(cells => cells.Length > 0)
        .ToList();

    /// <summary>The visible version of the part: everything before the templates of the filter variants.</summary>
    private static string Visible(string html)
    {
        var from = html.IndexOf("<div class=\"statsbody\">", StringComparison.Ordinal);
        if (from < 0)
        {
            return html; // the content of a variant: no wrapper
        }
        var end = html.IndexOf("<template", from, StringComparison.Ordinal);
        return end < 0 ? html[from..] : html[from..end];
    }

    private static string Between(string text, string start, string end)
    {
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
