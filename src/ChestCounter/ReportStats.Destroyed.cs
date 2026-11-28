using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// Opened or destroyed: the share of the player's chests destroyed instead of opened, over the filtered matches,
    /// and that share per week (Monday first, in the shown time zone, the last 12 weeks that have chests).
    /// </summary>
    internal static string? Destroyed(StatsContext c)
    {
        var chests = c.Matches.SelectMany(m => m.Chests).ToList();
        if (chests.Count == 0)
        {
            return null;
        }
        var destroyed = chests.Count(ch => ch.Destroyed);

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.opened_or_destroyed")}</h3><div class=\"tiles recs\">");
        sb.Append(Tile(Rate(100.0 * destroyed / chests.Count), L.S("stats.destroyed_share"), null));
        sb.Append(Tile(L.N(chests.Count - destroyed), L.S("stats.opened"), null));
        sb.Append(Tile(L.N(destroyed), L.S("stats.destroyed"), null));
        sb.Append("</div>");

        // One bar per week: the share of its chests that were destroyed, not opened.
        var weeks = c.Matches
            .Where(m => m.Chests.Count > 0)
            .GroupBy(m => DestroyedWeekStart(When(m).Date))
            .Select(g => new
            {
                Start = g.Key,
                Chests = g.Sum(m => m.Chests.Count),
                Destroyed = g.Sum(m => m.Chests.Count(ch => ch.Destroyed)),
            })
            .OrderByDescending(w => w.Start)
            .Take(12)
            .OrderBy(w => w.Start)
            .ToList();
        sb.Append("<div class=\"card chart\" id=\"c-stats-destroyed\"><div class=\"bars\">");
        foreach (var w in weeks)
        {
            var share = 100.0 * w.Destroyed / w.Chests;
            var h = (int)Math.Round(share);
            var tip = L.F("stats.week_tip", Day(w.Start), w.Destroyed, w.Chests);
            var cls = share <= 0 ? " zero" : "";
            sb.Append($"<div class=\"col\" aria-label=\"{H(tip)}\"><span class=\"tip\" style=\"bottom:calc({Math.Max(h, 3)}% + 6px)\">{H(tip)}</span>"
                + $"<div class=\"bar{cls}\" style=\"height:{h}%\"></div></div>");
        }
        sb.Append($"</div><div class=\"axis\"><span>{H(Day(weeks[0].Start))}</span><span>{H(Day(weeks[^1].Start))}</span></div></div></section>");
        return sb.ToString();
    }

    /// <summary>The Monday of the week a shown date falls in.</summary>
    private static DateTime DestroyedWeekStart(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
