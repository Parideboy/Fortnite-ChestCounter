using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// The other containers the player opened, by kind (ammo boxes, food boxes, loot cannons...): how many in total and
    /// per match, sorted by total. They are not chests: <see cref="MatchRecord.OtherInteractions"/> holds no chest kind,
    /// so nothing is counted twice with the chests of the other sections. Left out when every match adds up to zero.
    /// </summary>
    internal static string? Containers(StatsContext c)
    {
        var totals = new Dictionary<string, int>();
        foreach (var m in c.Matches)
        {
            // Older records have no dictionary: their two counters stand for it (as the chest type table does).
            var kinds = m.OtherInteractions.Count > 0
                ? m.OtherInteractions
                : new Dictionary<string, int> { [ChestKinds.AmmoBox] = m.AmmoBoxesOpened, [ChestKinds.OtherContainer] = m.OtherContainersOpened };
            foreach (var (kind, count) in kinds)
            {
                if (count > 0 && !ChestKinds.IsChest(kind))
                {
                    totals[kind] = totals.GetValueOrDefault(kind) + count;
                }
            }
        }
        var rows = totals.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).ToList();
        if (rows.Count == 0)
        {
            return null;
        }

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\"><h3 class=\"pirate\">{L.S("stats.containers")}</h3>");
        sb.Append($"<div class=\"snote\">{H(L.S("stats.containers_hint"))}</div><div class=\"card\"><table id=\"t-stats-containers\">");
        sb.Append($"<tr><th>{L.S("stats.container")}</th><th style=\"text-align:right\">{L.S("report.total")}</th>"
            + $"<th style=\"text-align:right\">{L.S("stats.per_match")}</th></tr>");
        foreach (var (kind, count) in rows)
        {
            sb.Append($"<tr><td>{H(L.Name(kind))}</td><td class=\"n num\">{L.N(count)}</td>"
                + $"<td class=\"n num\">{One((double)count / c.Matches.Count)}</td></tr>");
        }
        sb.Append("</table></div></section>");
        return sb.ToString();
    }
}
