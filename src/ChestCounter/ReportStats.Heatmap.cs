using System.Globalization;
using System.Text;

namespace ChestCounter;

public static partial class ReportStats
{
    /// <summary>
    /// When the player plays best: a grid of the weekdays (Monday first, named in the language of the page) by the hour
    /// a match started (time zone of the settings), each cell holding the chests per match of the matches of that slot
    /// and shaded by how good it is. Below it, the best weekday and the best 3-hour window, on the slots that hold at
    /// least <see cref="Minimum"/> matches (a single match is not a habit).
    /// </summary>
    internal static string? Heatmap(StatsContext c)
    {
        if (c.Matches.Count < 10)
        {
            return null;
        }

        var count = new int[7, 24];
        var chests = new int[7, 24];
        foreach (var m in c.Matches)
        {
            var shown = When(m);
            var day = ((int)shown.DayOfWeek + 6) % 7; // Monday = 0
            count[day, shown.Hour]++;
            chests[day, shown.Hour] += m.ChestsOpened;
        }
        var top = 0.0;
        for (var d = 0; d < 7; d++)
        {
            for (var h = 0; h < 24; h++)
            {
                if (count[d, h] > 0)
                {
                    top = Math.Max(top, (double)chests[d, h] / count[d, h]);
                }
            }
        }

        // Best weekday, and best 3-hour window (a weekday and 3 hours in a row), on the slots with enough matches. A
        // window counts only when all three of its hours hold a match: two empty hours are not a habit.
        var bestDay = -1;
        var bestWindowDay = -1;
        var bestWindowHour = 0;
        double bestDayValue = 0, bestWindowValue = 0;
        for (var d = 0; d < 7; d++)
        {
            var dayMatches = 0;
            var dayChests = 0;
            for (var h = 0; h < 24; h++)
            {
                dayMatches += count[d, h];
                dayChests += chests[d, h];
            }
            if (dayMatches >= Minimum && (double)dayChests / dayMatches > bestDayValue)
            {
                bestDayValue = (double)dayChests / dayMatches;
                bestDay = d;
            }
            for (var h = 0; h <= 21; h++)
            {
                var windowMatches = 0;
                var windowChests = 0;
                var windowHours = 0;
                for (var i = h; i < h + 3; i++)
                {
                    windowMatches += count[d, i];
                    windowChests += chests[d, i];
                    windowHours += count[d, i] > 0 ? 1 : 0;
                }
                if (windowHours == 3 && windowMatches >= Minimum && (double)windowChests / windowMatches > bestWindowValue)
                {
                    bestWindowValue = (double)windowChests / windowMatches;
                    bestWindowDay = d;
                    bestWindowHour = h;
                }
            }
        }

        var sb = new StringBuilder();
        sb.Append($"<section class=\"statsec\" id=\"s-heatmap\"><h3 class=\"pirate\">{L.S("stats.heatmap")}</h3>");
        sb.Append("<div class=\"card hmcard\"><div class=\"hmgrid\"><div></div>");
        for (var h = 0; h < 24; h++)
        {
            // A label every 3 hours: 24 of them do not fit side by side (a phone keeps every 6 hours, see report.css).
            var label = h % 3 == 0 ? H(HourLabel(h)) : "";
            sb.Append($"<div class=\"hmh\">{(h % 6 == 0 ? $"<span class=\"h6\">{label}</span>" : $"<span class=\"h3\">{label}</span>")}</div>");
        }
        for (var d = 0; d < 7; d++)
        {
            sb.Append($"<div class=\"hmd\">{H(Weekday(d))}</div>");
            for (var h = 0; h < 24; h++)
            {
                if (count[d, h] == 0)
                {
                    sb.Append("<div class=\"hmc none\"></div>");
                    continue;
                }
                var average = (double)chests[d, h] / count[d, h];
                var tip = L.F("stats.hm_cell", Weekday(d), Hour(h), Hour((h + 1) % 24), L.C(count[d, h], "report.match_2"), One(average));
                var shade = 0.18 + 0.82 * average / top;
                sb.Append($"<div class=\"hmc\" data-wd=\"{d}\" data-h=\"{h}\" style=\"--v:{shade.ToString("0.00", CultureInfo.InvariantCulture)}\""
                    + $" title=\"{H(tip)}\" aria-label=\"{H(tip)}\"></div>");
            }
        }
        sb.Append("</div></div><div class=\"hml\">");
        if (bestDay >= 0)
        {
            sb.Append($"<span>{H(L.F("stats.hm_best_day", Weekday(bestDay), One(bestDayValue)))}</span>");
        }
        if (bestWindowDay >= 0)
        {
            var window = $"{Weekday(bestWindowDay)} {Hour(bestWindowHour)}–{Hour((bestWindowHour + 3) % 24)}";
            sb.Append($"<span>{H(L.F("stats.hm_best_window", window, One(bestWindowValue)))}</span>");
        }
        sb.Append("</div></section>");
        return sb.ToString();
    }

    /// <summary>The matches a slot needs before it can be named the best one.</summary>
    private const int Minimum = 3;

    /// <summary>Name of a weekday, Monday = 0, in the language of the page ("Mon").</summary>
    private static string Weekday(int day) => new DateTime(2024, 1, 1).AddDays(day).ToString("ddd", Fr);

    /// <summary>A time of day, as the settings show it ("21:00" / "9:00 PM").</summary>
    private static string Hour(int hour) => new DateTime(2024, 1, 1, hour, 0, 0).ToString(L.TimePattern(), Fr);

    /// <summary>The short hour of the axis ("21" / "9 PM"), in the clock of the settings.</summary>
    private static string HourLabel(int hour) =>
        L.Clock24 ? hour.ToString("00", Fr) : new DateTime(2024, 1, 1, hour, 0, 0).ToString("htt", Fr);
}
