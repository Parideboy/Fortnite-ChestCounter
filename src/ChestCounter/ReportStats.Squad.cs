using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    private sealed class Mate
    {
        public string Name { get; set; } = "";
        public int Matches { get; set; }
        public int Chests { get; set; }
        public int Destroyed { get; set; }
    }

    /// <summary>
    /// The teammates the player plays with, from the matches of the filter: one row per teammate, grouped by Epic id
    /// when the replay gives one (a name can change) else by name, under the most recent name heard. Bots are left out.
    /// A teammate needs at least 2 matches together to be listed, and the ten best are kept: a single match says
    /// nothing. The last row is the player, to compare with: their own chests per match over every match of the filter.
    /// The figures come from the player's own replay, which only records what happens near them (the squad total of the
    /// report is marked inaccurate for the same reason).
    /// </summary>
    internal static string? Squad(StatsContext c)
    {
        // Newest first, as the filter passes them: the first name heard is the most recent one.
        var mates = new Dictionary<string, Mate>(StringComparer.Ordinal);
        foreach (var m in c.Matches)
        {
            foreach (var t in m.TeamChests.Where(t => !t.IsBot))
            {
                var key = string.IsNullOrEmpty(t.EpicId) ? "n:" + t.Name.Trim().ToLowerInvariant() : "id:" + t.EpicId;
                if (!mates.TryGetValue(key, out var mate))
                {
                    mates[key] = mate = new Mate { Name = t.Name };
                }
                mate.Matches++;
                mate.Chests += t.Chests;
                mate.Destroyed += t.Destroyed;
            }
        }
        var rows = mates.Values
            .Where(m => m.Matches >= 2)
            .OrderByDescending(m => (double)m.Chests / m.Matches)
            .ThenByDescending(m => m.Chests)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .Take(10)
            .ToList();
        if (rows.Count == 0)
        {
            return null;
        }

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.squad")}</h3>");
        sb.Append($"<div class=\"snote\">{H(L.S("stats.squad_hint"))} <span class=\"badge\">{H(L.S("report.inaccurate"))}</span></div>");
        sb.Append("<div class=\"card\"><table id=\"t-stats-squad\">");
        sb.Append($"<tr><th>{L.S("stats.teammate")}</th><th style=\"text-align:right\">{L.S("stats.matches_together")}</th>"
            + $"<th style=\"text-align:right\">{L.S("stats.chests_per_match")}</th><th style=\"text-align:right\">{L.S("stats.destroyed")}</th>"
            + $"<th style=\"text-align:right\">{L.S("report.total")}</th></tr>");
        foreach (var m in rows)
        {
            var share = m.Chests > 0 ? Rate(100.0 * m.Destroyed / m.Chests) : Dash;
            sb.Append($"<tr><td>{H(m.Name)}</td><td class=\"n num\">{L.N(m.Matches)}</td>"
                + $"<td class=\"n num\">{One((double)m.Chests / m.Matches)}</td><td class=\"n num\">{share}</td>"
                + $"<td class=\"n num\">{L.N(m.Chests)}</td></tr>");
        }
        // The player's own row: the same figures, over every match of the filter (they played all of them).
        var own = c.Matches.Sum(m => m.ChestsOpened);
        var ownDestroyed = c.Matches.Sum(m => m.Chests.Count(x => x.Destroyed));
        sb.Append($"<tr class=\"me\"><td>{H(L.S("stats.you"))}</td><td class=\"n num\">{L.N(c.Matches.Count)}</td>"
            + $"<td class=\"n num\">{One((double)own / c.Matches.Count)}</td>"
            + $"<td class=\"n num\">{(own > 0 ? Rate(100.0 * ownDestroyed / own) : Dash)}</td>"
            + $"<td class=\"n num\">{L.N(own)}</td></tr>");
        sb.Append("</table></div></section>");
        return sb.ToString();
    }
}
