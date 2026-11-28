using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// Chests and placement: the matches with a placement, grouped by chests opened (0–5, 6–10, 11–20, 21+), with
    /// their average placement, win rate and eliminations. A bucket no match falls in is left out. When the highest
    /// bucket places clearly better than the lowest (20% or more), one factual sentence says so.
    /// </summary>
    internal static string? Placement(StatsContext c)
    {
        var placed = c.Matches.Where(m => m.Placement is > 0).ToList();
        if (placed.Count < 5)
        {
            return null;
        }

        var rows = new (string Label, Func<MatchRecord, bool> In)[]
            {
                (L.S("stats.bucket_0_5"), m => m.ChestsOpened <= 5),
                (L.S("stats.bucket_6_10"), m => m.ChestsOpened is >= 6 and <= 10),
                (L.S("stats.bucket_11_20"), m => m.ChestsOpened is >= 11 and <= 20),
                (L.S("stats.bucket_21_up"), m => m.ChestsOpened >= 21),
            }
            .Select(b => (b.Label, Matches: placed.Where(b.In).ToList()))
            .Where(b => b.Matches.Count > 0)
            .Select(b => new
            {
                Label = b.Label,
                Matches = b.Matches,
                Placement = b.Matches.Average(m => m.Placement!.Value),
                Wins = b.Matches.Count(m => m.Placement == 1),
                // Eliminations are only known for the matches the player's own replay recorded.
                Elims = b.Matches.Where(m => m.Eliminations != null).Select(m => m.Eliminations!.Value).ToList(),
            })
            .ToList();

        string Right(string text) => $"<th style=\"text-align:right\">{text}</th>";
        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.chests_and_placement")}</h3><div class=\"card\"><table id=\"t-stats-placement\">");
        sb.Append($"<tr><th>{L.S("report.chests_4")}</th>{Right(L.S("stats.matches"))}{Right(L.S("report.placement"))}"
            + $"{Right(L.S("stats.win_rate"))}{Right(L.S("stats.eliminations"))}</tr>");
        foreach (var r in rows)
        {
            sb.Append($"<tr><td>{H(r.Label)}</td><td class=\"n num\">{L.N(r.Matches.Count)}</td><td class=\"n num\">{One(r.Placement)}</td>"
                + $"<td class=\"n num\">{Rate(100.0 * r.Wins / r.Matches.Count)}</td>"
                + $"<td class=\"n num\">{(r.Elims.Count > 0 ? One(r.Elims.Average()) : Dash)}</td></tr>");
        }
        sb.Append("</table>");

        // A lower placement number is a better finish: a 20% smaller average is a clear trend, not noise.
        if (rows.Count >= 2)
        {
            var lowest = rows[0];
            var highest = rows[^1];
            if ((lowest.Placement - highest.Placement) / lowest.Placement >= 0.20)
            {
                sb.Append($"<p class=\"statnote\">{H(L.F("stats.placement_trend",
                    highest.Label, L.N((int)Math.Round(highest.Placement)), L.N((int)Math.Round(lowest.Placement)), lowest.Label))}</p>");
            }
        }
        return sb.Append("</div></section>").ToString();
    }
}
