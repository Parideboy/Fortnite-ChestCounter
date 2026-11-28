using System.Net;
using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// The vehicles, other containers and squad sections of the statistics part (ReportStats): synthetic matches with fixed
/// UTC times, so the figures do not depend on the PC running the tests.
/// </summary>
public static class StatsSquad
{
    public static void Run()
    {
        var code = L.Code;
        var utc = L.UtcTimes;
        try
        {
            L.Set("en");
            L.UtcTimes = true;

            Vehicles();
            Containers();
            Squad();
            Hidden();
        }
        finally
        {
            L.UtcTimes = utc;
            L.Set(code);
        }
    }

    /// <summary>Totals, averages over the matches with a vehicle, share, longest drive, and the missing chests note.</summary>
    private static void Vehicles()
    {
        var matches = new List<MatchRecord>
        {
            Match("2026-11-05T10:00:00Z", 6, 600, 10000),
            Match("2026-11-04T10:00:00Z", 5, 300, 5000),
            Match("2026-11-03T10:00:00Z", 4, 0, 0),
            Match("2026-11-02T10:00:00Z", 3, 60, 2000),
        };
        matches[1].UnrecordedVehicleLoot = 3; // flagged: the note is shown
        var section = Section(Html(matches), "Vehicles");

        var tiles = Tiles(section);
        Assert(tiles.GetValueOrDefault("Time in vehicles") == "16 min", "vehicles: total time with its unit");
        Assert(tiles.GetValueOrDefault("Distance driven") == "17.0 km", "vehicles: total distance in km with one decimal");
        Assert(tiles.GetValueOrDefault("Time per match with a vehicle") == "5 min", "vehicles: time averaged over the vehicle matches only");
        Assert(tiles.GetValueOrDefault("Distance per match with a vehicle") == "5.7 km", "vehicles: distance averaged over the vehicle matches only");
        Assert(tiles.GetValueOrDefault("Matches with a vehicle") == "75.0%", "vehicles: share of the matches with a vehicle");
        Assert(tiles.GetValueOrDefault("Longest drive") == "10.0 km", "vehicles: longest drive in km");
        Assert(section.Contains("5 Nov"), "vehicles: the date of the longest drive");
        Assert(section.Contains("⚠") && section.Contains("Fortnite did not record"), "vehicles: missing chests note");
    }

    /// <summary>Totals and per-match averages by kind, sorted by total, no chest counted twice.</summary>
    private static void Containers()
    {
        var matches = new List<MatchRecord>
        {
            Match("2026-11-05T10:00:00Z", 6, 0, 0),
            Match("2026-11-04T10:00:00Z", 5, 0, 0),
            Match("2026-11-03T10:00:00Z", 4, 0, 0),
            Match("2026-11-02T10:00:00Z", 3, 0, 0),
        };
        matches[0].OtherInteractions = new() { [ChestKinds.AmmoBox] = 4, [ChestKinds.FoodBox] = 2 };
        matches[1].OtherInteractions = new() { [ChestKinds.AmmoBox] = 2, [ChestKinds.Cannon] = 1 };
        matches[1].AmmoBoxesOpened = 2;
        // A record of an older version: no dictionary, the two counters stand for it.
        matches[2].AmmoBoxesOpened = 3;
        // A chest kind in the dictionary of a damaged record must not be counted here again.
        matches[3].OtherInteractions = new() { [ChestKinds.FoodBox] = 1, [ChestKinds.Normal] = 99 };
        var section = Section(Html(matches), "Other containers");

        var rows = Rows(section, "t-stats-containers");
        Assert(rows.Count == 3, "containers: one row per kind, chests left out");
        Same(rows[0], new[] { "Ammo box", "9", "2.3" }, "containers: ammo boxes");
        Same(rows[1], new[] { "Food box", "3", "0.8" }, "containers: food boxes");
        Same(rows[2], new[] { "Loot cannon", "1", "0.3" }, "containers: loot cannons");
    }

    /// <summary>Grouping, most recent name, bots, the 2-match rule, the top 10 and the player's own row.</summary>
    private static void Squad()
    {
        var matches = new List<MatchRecord>
        {
            Match("2026-11-05T10:00:00Z", 6, 0, 0),
            Match("2026-11-04T10:00:00Z", 5, 0, 0),
            Match("2026-11-03T10:00:00Z", 4, 0, 0),
            Match("2026-11-02T10:00:00Z", 3, 0, 0),
        };
        matches[0].Chests = new() { new ChestRecord { Kind = ChestKinds.Normal, Destroyed = true } };
        matches[0].TeamChests = new()
        {
            Mate("Alice", "e1", 5, 1),
            Mate("<script>alert(1)</script>", "e7", 2, 0),
            Mate("Bob", null, 2, 0),
            Mate("Bot 12", null, 99, 0, isBot: true),
            Mate("One match only", "e9", 1, 0),
        };
        matches[1].TeamChests = new() { Mate("Alice renamed", "e1", 3, 0), Mate("bob", null, 4, 0), Mate("<script>alert(1)</script>", "e7", 1, 0) };
        matches[2].TeamChests = new() { Mate("Alice", "e1", 4, 0) };
        var section = Section(Html(matches), "Squad");

        var rows = Rows(section, "t-stats-squad");
        Assert(rows.Count == 4, "squad: 3 teammates with 2 matches or more, plus the player");
        Same(rows[0], new[] { "Alice", "3", "4.0", "8.3%", "12" }, "squad: grouped by Epic id, under the most recent name");
        Same(rows[1], new[] { "Bob", "2", "3.0", "0.0%", "6" }, "squad: grouped by name when there is no Epic id");
        Same(rows[2], new[] { "<script>alert(1)</script>", "2", "1.5", "0.0%", "3" }, "squad: a 2-match teammate");
        Same(rows[3], new[] { "You", "4", "4.5", "5.6%", "18" }, "squad: the player's own row");
        Assert(section.Contains("&lt;script&gt;alert(1)&lt;/script&gt;") && !section.Contains("<script>"), "squad: name escaped");
        Assert(!section.Contains("Bot 12") && !section.Contains("One match only"), "squad: bots and single matches left out");

        // 12 teammates of 2 matches each over 12 matches: the 10 best are kept.
        var many = new List<MatchRecord>();
        for (var i = 0; i < 12; i++)
        {
            var match = Match($"2026-11-{20 - i:00}T10:00:00Z", 1, 0, 0);
            foreach (var n in new[] { i, (i + 1) % 12 })
            {
                match.TeamChests.Add(Mate("Mate " + (n + 1).ToString("00"), "m" + n, n + 1, 0));
            }
            many.Add(match);
        }
        var cut = Section(Html(many), "Squad");
        var cutRows = Rows(cut, "t-stats-squad");
        Assert(cutRows.Count == 11, "squad: top 10 plus the player's row");
        Assert(cutRows[0][0] == "Mate 12" && cutRows[9][0] == "Mate 03", "squad: the ten best keep their order");
        Assert(!cut.Contains("Mate 01") && !cut.Contains("Mate 02"), "squad: the 11th and 12th are cut");
        // The match filter variants hold the section too.
        var html = Html(many);
        Assert(Between(html, "<template data-stats-n=\"10\">", "</template>").Contains("t-stats-squad"), "squad: the 10 chip holds the section");
    }

    /// <summary>No vehicle, no container, no teammate with 2 matches: the three sections are left out.</summary>
    private static void Hidden()
    {
        var matches = new List<MatchRecord> { Match("2026-11-05T10:00:00Z", 6, 0, 0), Match("2026-11-04T10:00:00Z", 5, 0, 0) };
        matches[0].TeamChests = new() { Mate("Alice", "e1", 2, 0) };
        var html = Html(matches);
        Assert(!html.Contains("t-stats-containers"), "containers: hidden when every kind is zero");
        Assert(!html.Contains("t-stats-squad"), "squad: hidden when no teammate has 2 matches");
        Assert(!html.Contains(">Vehicles</h3>"), "vehicles: hidden when no match has vehicle data");
        Assert(html.Contains("t-stats-modes"), "the other sections are still there");
    }

    private static MatchRecord Match(string utc, int chests, int vehicleSeconds, int vehicleMeters) => new()
    {
        PlayerName = "stats-player",
        SessionId = utc,
        MatchStartUtc = DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal),
        Playlist = "Playlist_DefaultSolo",
        ChestsOpened = chests,
        VehicleSeconds = vehicleSeconds,
        VehicleMeters = vehicleMeters,
        AnalyzerVersion = ReplayAnalyzer.CurrentVersion,
    };

    private static TeamChestCount Mate(string name, string? epicId, int chests, int destroyed, bool isBot = false) =>
        new() { Name = name, EpicId = epicId, Chests = chests, Destroyed = destroyed, IsBot = isBot };

    private static string Html(IReadOnlyList<MatchRecord> matches) =>
        ReportStats.Html(matches, new Config(), new DateTime(2026, 11, 25, 8, 0, 0, DateTimeKind.Utc));

    /// <summary>The section of the visible version whose title is <paramref name="title"/>.</summary>
    private static string Section(string html, string title)
    {
        var from = Visible(html).IndexOf("<div class=\"statsbody\">", StringComparison.Ordinal);
        var body = html[from..];
        var start = body.IndexOf(title + "</h3>", StringComparison.Ordinal);
        Assert(start >= 0, "missing section " + title);
        start = body.LastIndexOf("<section class=\"statsec\">", start, StringComparison.Ordinal);
        return body[start..body.IndexOf("</section>", start, StringComparison.Ordinal)];
    }

    private static Dictionary<string, string> Tiles(string html) => Regex
        .Matches(html, "<div class=\"tile\"><div class=\"v num\">([^<]*)</div><div class=\"l\">([^<]*)</div>")
        .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);

    private static List<string[]> Rows(string html, string table) => Regex
        .Matches(Between(html, "<table id=\"" + table + "\">", "</table>"), "<tr[^>]*>(.*?)</tr>")
        .Select(r => Regex.Matches(r.Groups[1].Value, "<td[^>]*>(.*?)</td>").Select(c => WebUtility.HtmlDecode(c.Groups[1].Value)).ToArray())
        .Where(cells => cells.Length > 0)
        .ToList();

    private static string Visible(string html)
    {
        var end = html.IndexOf("<template", StringComparison.Ordinal);
        return end < 0 ? html : html[..end];
    }

    private static string Between(string text, string start, string end)
    {
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert(from >= 0, "missing " + start);
        from += start.Length;
        return text[from..text.IndexOf(end, from, StringComparison.Ordinal)];
    }

    private static void Assert(bool value, string message)
    {
        if (!value)
        {
            throw new Exception(message);
        }
    }

    private static void Same(string[] found, string[] expected, string what) =>
        Assert(found.SequenceEqual(expected), $"{what}: [{string.Join(" | ", found)}], expected [{string.Join(" | ", expected)}]");
}
