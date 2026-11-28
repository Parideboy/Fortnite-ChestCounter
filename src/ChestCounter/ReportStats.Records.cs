using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// Personal records, one tile each: the match with the most chests, the best day, the best Victory Royale, how many
    /// Victory Royales, the longest run of consecutive days played, and the match with the most eliminations.
    /// A tie goes to the earliest match (or day).
    /// </summary>
    internal static string? Records(StatsContext c)
    {
        var matches = c.Matches;
        if (matches.Count == 0)
        {
            return null;
        }

        // Oldest first: a tie keeps the first record (the earliest match).
        static MatchRecord? BestOf(IEnumerable<MatchRecord> list, Func<MatchRecord, double> value)
        {
            MatchRecord? best = null;
            var top = double.NegativeInfinity;
            foreach (var m in list.Reverse())
            {
                var v = value(m);
                if (v > top)
                {
                    top = v;
                    best = m;
                }
            }
            return best;
        }

        // Days of the chart's time zone (local time or UTC, from the settings).
        var days = matches
            .GroupBy(m => When(m).Date)
            .Select(g => (Day: g.Key, Chests: g.Sum(m => m.ChestsOpened), Count: g.Count()))
            .OrderBy(d => d.Day)
            .ToList();
        var bestDay = days[0];
        foreach (var d in days)
        {
            if (d.Chests > bestDay.Chests)
            {
                bestDay = d;
            }
        }
        var run = 1;
        var bestRun = 1;
        for (var i = 1; i < days.Count; i++)
        {
            run = days[i].Day == days[i - 1].Day.AddDays(1) ? run + 1 : 1;
            bestRun = Math.Max(bestRun, run);
        }

        var wins = matches.Where(m => m.Placement == 1).ToList();
        var bestWin = BestOf(wins, m => m.ChestsOpened);
        var bestMatch = BestOf(matches, m => m.ChestsOpened);
        var bestElims = BestOf(matches.Where(m => m.Eliminations != null), m => m.Eliminations!.Value);

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.records")}</h3><div class=\"tiles recs\">");
        if (bestMatch != null)
        {
            sb.Append(Tile(L.N(bestMatch.ChestsOpened), L.S("stats.most_chests_in_one_match"), DayAndMode(bestMatch)));
        }
        sb.Append(Tile(L.N(bestDay.Chests), L.S("stats.best_day"), $"{H(Day(bestDay.Day))} · {H(L.C(bestDay.Count, "report.match_2"))}"));
        if (bestWin != null)
        {
            sb.Append(Tile(L.N(bestWin.ChestsOpened), L.S("stats.most_chests_in_a_victory"), DayAndMode(bestWin)));
        }
        sb.Append(Tile(L.N(wins.Count), L.S("stats.victory_royales"), null));
        sb.Append(Tile(L.N(bestRun), L.S("stats.longest_run"), H(L.C(bestRun, "stats.day"))));
        if (bestElims != null)
        {
            sb.Append(Tile(L.N(bestElims.Eliminations!.Value), L.S("stats.most_eliminations_in_one_match"), DayAndMode(bestElims)));
        }
        sb.Append("</div></section>");
        return sb.ToString();
    }

    /// <summary>A record as a tile of the report's tiles: the figure, what it is, and when (already escaped).</summary>
    private static string Tile(string value, string label, string? sub) =>
        $"<div class=\"tile\"><div class=\"v num\">{value}</div><div class=\"l\">{H(label)}</div>{(sub != null ? $"<div class=\"s\">{sub}</div>" : "")}</div>";
}
