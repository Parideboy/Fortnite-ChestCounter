using System.Globalization;
using System.Net;
using System.Text;

namespace ChestCounter;

/// <summary>
/// The "Statistics" part of the report: records and per-mode figures, computed from the matches the match filter covers.
///
/// <para>One section = one statistic = one method of this partial class, listed in <see cref="Sections"/>, in page order.
/// To add one: create <c>ReportStats.MyStat.cs</c> (same <c>partial class ReportStats</c>) with
/// <c>internal static string? MyStat(StatsContext c)</c>, returning a <c>&lt;section class="statsec"&gt;</c> that holds a
/// <c>&lt;h3 class="pirate"&gt;</c> title and the existing card / table / tiles classes of <c>Web/report.css</c>, and
/// <c>null</c> (or "") when there is not enough data (the section is then left out). Then add one line to
/// <see cref="Sections"/>: <c>("mystat", MyStat)</c>. Nothing else: the match filter variants are rendered by
/// <see cref="Html"/>, which calls every section again on the N newest matches.</para>
///
/// <para>The page script never computes a statistic: <see cref="Html"/> writes the part once per filter choice (1, 3, 5,
/// 10, 20 and All). The All version is the visible one; the others sit in <c>&lt;template data-stats-n="N"&gt;</c>
/// elements that <c>Web/report.js</c> copies over the visible part when the chip changes. A variant holding the same
/// matches as a bigger one is not written at all (50 with fewer than 50 matches = All): the script then shows All.</para>
/// </summary>
public static partial class ReportStats
{
    /// <summary>
    /// The sections of the part, in page order. Every section gets the matches the filter covers (newest first) and
    /// returns the HTML of its section, or null/"" to be left out.
    /// </summary>
    public static readonly (string Id, Func<StatsContext, string?> Render)[] Sections =
    {
        ("records", Records),
        ("modes", Modes),
        ("pace", Pace),
        ("placement", Placement),
        ("drystreak", DryStreak),
        ("heatmap", Heatmap),
        ("destroyed", Destroyed),
        ("vehicles", Vehicles),
        ("containers", Containers),
        ("squad", Squad),
    };

    /// <summary>The filter choices a variant is written for (the "All" chip is the default, visible content).</summary>
    private static readonly int[] Variants = { 1, 3, 5, 10, 20, 50 };

    /// <summary>
    /// The whole part, or "" when there is no match to show. <paramref name="matches"/>: the counted matches of the
    /// profile shown, newest first, as the chips of the filter count them (the N newest are its first N).
    /// </summary>
    public static string Html(IReadOnlyList<MatchRecord> matches, Config config, DateTime nowUtc)
    {
        if (matches.Count == 0)
        {
            return "";
        }
        var sb = new StringBuilder();
        sb.Append($"<section class=\"stats\" id=\"stats\"><h2 class=\"pirate\">{L.S("stats.statistics")}</h2><div class=\"statsbody\">");
        sb.Append(Body(matches, config, nowUtc)).Append("</div>");
        foreach (var n in Variants)
        {
            // Same matches as a bigger choice (50 with 30 matches = All): that one is shown for both chips.
            if (n >= matches.Count)
            {
                continue;
            }
            sb.Append($"<template data-stats-n=\"{n}\">").Append(Body(matches.Take(n).ToList(), config, nowUtc)).Append("</template>");
        }
        return sb.Append("</section>").ToString();
    }

    private static string Body(IReadOnlyList<MatchRecord> matches, Config config, DateTime nowUtc)
    {
        var context = new StatsContext(matches, config, nowUtc);
        var sb = new StringBuilder();
        foreach (var (_, render) in Sections)
        {
            sb.Append(render(context));
        }
        return sb.ToString();
    }

    /// <summary>HTML-escaped, as everywhere in the report.</summary>
    internal static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

    /// <summary>The culture of the figures (3,5 in French, 3.5 in English).</summary>
    internal static CultureInfo Fr => L.Culture;

    /// <summary>Start of a match as shown (local time or UTC, from the settings).</summary>
    internal static DateTime When(MatchRecord m) => L.Shown(m.MatchStartUtc ?? m.AnalyzedAtUtc);

    /// <summary>A short date ("5 Nov"), in the time zone of the settings.</summary>
    internal static string Day(DateTime shown) => shown.ToString(L.S("report.d_mmm"), Fr);

    /// <summary>The mode of a match, as the report names it ("Solo", "Zero Build · Duos", "Ranked · Squads").</summary>
    internal static string Mode(MatchRecord m) => Pretty.Playlist(m.Playlist);

    /// <summary>A date and a mode, as the small line of a record ("5 Nov · Solo").</summary>
    internal static string DayAndMode(MatchRecord m) => $"{H(Day(When(m)))} · {H(Mode(m))}";
}

/// <summary>What a section of the statistics receives.</summary>
/// <param name="Matches">The matches the figures cover: the N newest of the profile shown, newest first (fewer than all
/// when a variant of the match filter is written).</param>
/// <param name="Config">The settings, for the sections that show something according to them.</param>
/// <param name="NowUtc">The moment the report is written ("this week", countdowns).</param>
public sealed record StatsContext(IReadOnlyList<MatchRecord> Matches, Config Config, DateTime NowUtc);
