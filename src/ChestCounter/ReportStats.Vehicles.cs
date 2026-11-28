using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// Time and distance spent in vehicles (driver or passenger): the totals of the matches shown, what a match with a
    /// vehicle averages, the share of the matches that had one, and the longest drive. A match counts as a vehicle match
    /// from one second or one metre on. Left out when no match of the filter has vehicle data.
    /// </summary>
    internal static string? Vehicles(StatsContext c)
    {
        // Newest first, as the filter passes them: a tie for the longest drive goes to the earliest match.
        var used = c.Matches.Where(m => m.VehicleSeconds > 0 || m.VehicleMeters > 0).ToList();
        if (used.Count == 0)
        {
            return null;
        }
        var seconds = used.Sum(m => m.VehicleSeconds);
        var meters = used.Sum(m => m.VehicleMeters);
        MatchRecord? longest = null;
        foreach (var m in used.AsEnumerable().Reverse())
        {
            if (longest == null || m.VehicleMeters > longest.VehicleMeters)
            {
                longest = m;
            }
        }

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.vehicles")}</h3><div class=\"tiles veh\">");
        sb.Append(Tile(Clock(seconds), L.S("stats.time_in_vehicles"), null));
        sb.Append(Tile(Km(meters), L.S("stats.distance_driven"), null));
        sb.Append(Tile(Clock(seconds / used.Count), L.S("stats.time_per_vehicle_match"), H(L.C(used.Count, "report.match_2"))));
        sb.Append(Tile(Km(meters / (double)used.Count), L.S("stats.distance_per_vehicle_match"), H(L.C(used.Count, "report.match_2"))));
        sb.Append(Tile(Rate(100.0 * used.Count / c.Matches.Count), L.S("stats.matches_with_vehicle"), null));
        if (longest != null)
        {
            sb.Append(Tile(Km(longest.VehicleMeters), L.S("stats.longest_drive"), DayAndMode(longest)));
        }
        sb.Append("</div>");
        var blind = c.Matches.Count(m => m.VehicleChestsMissing);
        if (blind > 0)
        {
            sb.Append($"<div class=\"snote\">⚠ {H(L.C(blind, "report.match_2"))} · {H(L.S("report.fortnite_did_not_record_what_your"))}</div>");
        }
        return sb.Append("</section>").ToString();
    }

    /// <summary>A duration with its unit ("1 h 05 min", "16 min", "52 s"): a bare "1:05" reads as h:mm or m:ss.</summary>
    private static string Clock(int seconds) => seconds >= 3600 ? $"{seconds / 3600} h {seconds % 3600 / 60:00} min"
        : seconds >= 60 ? $"{seconds / 60} min" : $"{seconds} s";

    /// <summary>A distance in kilometres with one decimal ("12.4 km"), from the metres the analyzer saves.</summary>
    private static string Km(double meters) => (meters / 1000).ToString("0.0", Fr) + " km";
}
