using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// Looting pace: chests per minute, the average time of the first chest, and the average number of chests the
    /// player has by the end of each minute of the match, up to the 90th percentile of the match lengths.
    ///
    /// <para>The times of the chests are replay seconds: 0 is the start of the replay, the start of the match (the bus
    /// flight included), not the moment the player lands. The first chest is a time from that start.</para>
    /// </summary>
    internal static string? Pace(StatsContext c)
    {
        // Chest times only exist for the matches whose chests the analyzer recorded.
        var withChests = c.Matches.Where(m => m.Chests.Count > 0).ToList();
        if (withChests.Count < 3)
        {
            return null;
        }

        var timed = c.Matches.Where(m => m.DurationSeconds is > 0).ToList();
        var minutes = timed.Sum(m => m.DurationSeconds!.Value) / 60.0;
        var perMinute = minutes > 0 ? timed.Sum(m => m.ChestsOpened) / minutes : (double?)null;
        var first = withChests.Average(m => (double)m.Chests.Min(ch => ch.TimeSeconds));

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.pace")}</h3><div class=\"tiles recs\">");
        sb.Append(Tile(perMinute is double v ? PaceTwo(v) : Dash, L.S("stats.chests_per_minute"), null));
        sb.Append(Tile(PaceClock(first), L.S("stats.first_chest"), H(L.S("stats.after_start"))));
        sb.Append("</div>");

        // One bar per minute, up to the 90th percentile of the match lengths: the long tail would only add empty bars.
        if (timed.Count > 0)
        {
            var lengths = timed.Select(m => m.DurationSeconds!.Value).OrderBy(s => s).ToList();
            var p90 = lengths[Math.Min(lengths.Count - 1, (int)Math.Ceiling(0.9 * lengths.Count) - 1)];
            var buckets = Math.Max(1, (int)Math.Ceiling(p90 / 60.0));
            var curve = Enumerable.Range(1, buckets)
                .Select(k => withChests.Average(m => (double)m.Chests.Count(ch => ch.TimeSeconds <= k * 60)))
                .ToList();
            var max = Math.Max(1.0, curve.Max());
            sb.Append("<div class=\"card chart\" id=\"c-stats-pace\"><div class=\"bars\">");
            for (var i = 0; i < buckets; i++)
            {
                var value = curve[i];
                var h = (int)Math.Round(100.0 * value / max);
                var tip = L.F("stats.curve_tip", i, i + 1, One(value));
                var cls = value <= 0 ? " zero" : "";
                sb.Append($"<div class=\"col\" aria-label=\"{H(tip)}\"><span class=\"tip\" style=\"bottom:calc({Math.Max(h, 3)}% + 6px)\">{H(tip)}</span>"
                    + $"<div class=\"bar{cls}\" style=\"height:{h}%\"></div></div>");
            }
            sb.Append($"</div><div class=\"axis\"><span>{H(L.F("stats.n_min", 0))}</span><span>{H(L.F("stats.n_min", buckets))}</span></div></div>");
        }
        return sb.Append("</section>").ToString();
    }

    /// <summary>A time from the start of the match, in minutes and seconds ("1:11").</summary>
    private static string PaceClock(double seconds)
    {
        var t = (int)Math.Round(seconds);
        return $"{t / 60}:{t % 60:00}";
    }

    /// <summary>A rate with two decimals ("0.48"): one would hide the difference between slow and fast matches.</summary>
    private static string PaceTwo(double v) => v.ToString("0.00", Fr);
}
