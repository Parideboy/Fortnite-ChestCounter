using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// How dry the treasure hunt runs: the chests opened since the player's last own treasure (the team's treasures are
    /// not the player's), the chests per treasure of these matches, and the longest run of chests without a treasure
    /// (the runs cut by the ends of the history included, like the current one). History, not odds: the "Your chances"
    /// part of the page says what the next chest may give.
    ///
    /// <para>A treasure without a time cannot be placed among the chests of its match: that match gives no chest to the
    /// streaks, and the streak in progress stops at its last treasure (the matches after it are counted again).</para>
    /// </summary>
    internal static string? DryStreak(StatsContext c)
    {
        if (c.Matches.Count == 0)
        {
            return null;
        }
        // Oldest first: the streaks read the matches in the order they were played.
        var matches = c.Matches.OrderBy(m => m.MatchStartUtc ?? m.AnalyzedAtUtc).ToList();
        var chests = matches.Sum(m => m.ChestsOpened);
        var treasures = matches.Sum(m => m.TreasureFinds.Count);

        // No treasure yet: a lone streak figure has no average to be read against, so the section says so in one line
        // (and nothing at all when no chest was opened either).
        if (treasures == 0)
        {
            return chests == 0
                ? null
                : $"<section class=\"statsec\" id=\"s-drystreak\"><h3 class=\"pirate\">{L.S("stats.dry_streak")}</h3>"
                    + $"<p class=\"dnote\">{H(L.F("stats.dry_no_treasure", L.N(chests)))}</p></section>";
        }

        var longest = 0;
        var since = 0; // chests of the streak in progress
        MatchRecord? lastTreasure = null;
        foreach (var m in matches)
        {
            if (m.TreasureFinds.Count == 0)
            {
                since += m.ChestsOpened;
                continue;
            }
            lastTreasure = m;
            // The times are needed to know which chests came before and after each treasure.
            if (m.TreasureFinds.Any(f => f.ObtainedAtSeconds == null) || m.Chests.Count != m.ChestsOpened)
            {
                longest = Math.Max(longest, since);
                since = 0;
                continue;
            }
            var chestTimes = m.Chests.Select(x => x.TimeSeconds).OrderBy(t => t).ToList();
            var previous = float.NegativeInfinity;
            foreach (var at in m.TreasureFinds.Select(f => f.ObtainedAtSeconds!.Value).OrderBy(t => t))
            {
                since += chestTimes.Count(t => t >= previous && t < at);
                longest = Math.Max(longest, since);
                since = 0;
                previous = at;
            }
            since += chestTimes.Count(t => t >= previous);
        }

        // The same chests per treasure as the treasure tile of the header ("1 every N chests").
        var every = (int)Math.Round((double)chests / treasures);
        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\" id=\"s-drystreak\"><h3 class=\"pirate\">{L.S("stats.dry_streak")}</h3><div class=\"tiles dry\">");
        sb.Append(Tile(L.N(since), L.S("stats.dry_since_last"), lastTreasure != null ? DayAndMode(lastTreasure) : null));
        sb.Append(Tile(L.N(longest), L.S("stats.dry_longest"), null));
        sb.Append("</div>");
        sb.Append($"<p class=\"dnote\">{H(L.F("stats.dry_average", L.N(every), L.C(treasures, "stats.treasure_2")))}</p>");
        sb.Append("</section>");
        return sb.ToString();
    }
}
