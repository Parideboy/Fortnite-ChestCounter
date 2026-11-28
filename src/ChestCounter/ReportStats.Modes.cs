using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// One row per mode, as the report names them (Solo, Duos, Trios, Squads, × Zero Build, ranked flagged): how many
    /// matches, and what they average. An average some matches cannot feed (no placement, no elimination count) is
    /// taken on the matches that have the number; when none has it, a dash is shown instead of a 0.
    /// </summary>
    internal static string? Modes(StatsContext c)
    {
        if (c.Matches.Count == 0)
        {
            return null;
        }
        var rows = c.Matches
            .GroupBy(Mode)
            .Select(g => new
            {
                Label = g.Key,
                Count = g.Count(),
                Chests = g.Average(m => m.ChestsOpened),
                Placed = g.Where(m => m.Placement is > 0).ToList(),
                Wins = g.Count(m => m.Placement == 1),
                Elims = g.Where(m => m.Eliminations != null).Select(m => m.Eliminations!.Value).ToList(),
            })
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.Label, StringComparer.Ordinal)
            .ToList();

        string Right(string text) => $"<th style=\"text-align:right\">{text}</th>";
        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.by_mode")}</h3><div class=\"card\"><table id=\"t-stats-modes\">");
        sb.Append($"<tr><th>{L.S("report.mode")}</th>{Right(L.S("stats.matches"))}{Right(L.S("stats.chests_per_match"))}"
            + $"{Right(L.S("report.placement"))}{Right(L.S("stats.win_rate"))}{Right(L.S("stats.eliminations"))}</tr>");
        foreach (var r in rows)
        {
            sb.Append($"<tr><td>{H(r.Label)}</td><td class=\"n num\">{L.N(r.Count)}</td><td class=\"n num\">{One(r.Chests)}</td>"
                + $"<td class=\"n num\">{(r.Placed.Count > 0 ? One(r.Placed.Average(m => m.Placement!.Value)) : Dash)}</td>"
                + $"<td class=\"n num\">{(r.Placed.Count > 0 ? Rate(100.0 * r.Wins / r.Placed.Count) : Dash)}</td>"
                + $"<td class=\"n num\">{(r.Elims.Count > 0 ? One(r.Elims.Average()) : Dash)}</td></tr>");
        }
        sb.Append("</table></div></section>");
        return sb.ToString();
    }

    /// <summary>An average with one decimal ("6.0", "2.7").</summary>
    private static string One(double v) => v.ToString("0.0", Fr);

    /// <summary>A percentage ("33.3%" in English, "33,3 %" in the other languages, as the chances are written).</summary>
    private static string Rate(double percent) => percent.ToString("0.0", Fr) + (L.Code == "en" ? "%" : " %");

    /// <summary>A number that no match of the mode gives: a dash, not a 0.</summary>
    private const string Dash = "—";
}
