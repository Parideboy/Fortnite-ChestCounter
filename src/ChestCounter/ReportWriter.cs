using System.Globalization;
using System.Net;
using System.Text;

namespace ChestCounter;

public static class Pretty
{
    public static string Playlist(string? playlist)
    {
        if (string.IsNullOrEmpty(playlist))
        {
            return L.S("report.unknown_mode");
        }

        var p = playlist.ToLowerInvariant();
        var parts = new List<string>();
        if (p.Contains("habanero") || p.Contains("ranked")) parts.Add(L.S("report.ranked"));
        if (p.Contains("nobuild")) parts.Add(L.S("report.zero_build"));
        if (p.Contains("solo")) parts.Add(L.S("report.solo"));
        else if (p.Contains("duo")) parts.Add(L.S("report.duos"));
        else if (p.Contains("trio")) parts.Add(L.S("report.trios"));
        else if (p.Contains("squad")) parts.Add(L.S("report.squads"));
        return parts.Count > 0 ? string.Join(" · ", parts) : playlist.Replace("Playlist_", "");
    }

    public static string Placement(MatchRecord m)
    {
        if (m.Placement is not int place || place <= 0)
        {
            return L.S("report.unknown_placement");
        }
        if (place == 1)
        {
            return L.S("report.victory_royale");
        }
        return m.TotalPlayers is int total && total > 0 ? $"{L.Ordinal(place)} / {total}" : L.Ordinal(place);
    }

    public static string Clock(float seconds)
    {
        var s = (int)seconds;
        return $"{s / 60}:{s % 60:00}";
    }

    /// <summary>"à 7:16 · Coffre rare" (certain) or "vers 5:04 · Coffre rare (probable)".</summary>
    public static string Obtained(TreasureFind f)
    {
        if (f.ObtainedAtSeconds is not float t)
        {
            return L.S("report.time_and_source_unknown");
        }
        var when = f.TimeExact ? $"{L.S("report.at")} {Clock(t)}" : $"{L.S("report.around")} {Clock(t)}";
        return f.SourceCertain ? $"{when} · {f.SourceLabel}" : $"{when} · {f.SourceLabel} ({Likely})";
    }

    public static string Likely => L.S("report.likely_2");

    public static string ItemName(string item)
    {
        var name = item;
        foreach (var prefix in new[] { "WID_", "Athena", "AmmoData" })
        {
            name = name.Replace(prefix, "");
        }
        return name.Replace("_", " ").Trim();
    }
}

/// <summary>Replays analyzed so far / to analyze, shown as a loading card in the report.</summary>
public sealed record ScanProgress(int Done, int Total);

public static class ReportWriter
{
    public static readonly DateTime SessionStartUtc = DateTime.UtcNow;

    /// <summary>Set while several replays are being analyzed: the report shows a loading card and refreshes faster.</summary>
    public static volatile ScanProgress? Progress;

    /// <summary>A match belongs to this session if it ended after the tool was started (backlog replays do not count).</summary>
    public static bool IsThisSession(MatchRecord m)
    {
        var start = m.MatchStartUtc ?? m.AnalyzedAtUtc;
        if (start.Kind == DateTimeKind.Unspecified)
        {
            start = DateTime.SpecifyKind(start, DateTimeKind.Utc);
        }
        var end = start.ToUniversalTime().AddSeconds(m.DurationSeconds ?? 0);
        return end >= SessionStartUtc.AddMinutes(-2);
    }
    private static CultureInfo Fr => L.Culture;

    public static void WriteAll(Store store, Config config, TrackerData data)
    {
        try
        {
            var view = Profiles.View(data, config);
            WriteAtomic(store.ReportPath, Report(config, view, Profiles.List(data)));
            // The OBS page keeps what the overlay shows (a match in progress stays "live"), in the chosen style.
            OverlayStyle = config.OverlayStyle;
            WriteAtomic(store.OverlayPath, Overlay(LastOverlay ?? OverlayModel.Build(view, null, false, config.ShowSquadTotal)));
            WriteAtomic(store.CsvPath, Csv(data));
        }
        catch (Exception ex)
        {
            Console.WriteLine(L.F("report.cannot_write_the_report", ex.Message));
        }
    }

    private static void WriteAtomic(string path, string content)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, content, new UTF8Encoding(false));
        File.Move(tmp, path, overwrite: true);
    }

    private static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

    /// <summary>Start of a match as shown (local time or UTC, from the settings).</summary>
    private static DateTime When(MatchRecord m) => L.Shown(m.MatchStartUtc ?? m.AnalyzedAtUtc);

    /// <summary>A short date and time ("Nov 8, 6:00 AM"), shown in local time or UTC.</summary>
    private static string ShortWhen(DateTime utc) => L.Shown(utc).ToString(L.S("report.mmm_d") + L.TimePattern(), Fr) + L.Zone;

    // "Logbook" look (direction A): parchment cards on a night-sea background (a day version follows Windows' light
    // mode). Titles use the embedded Pirata One font; figures use Bahnschrift, installed with Windows.
    private static readonly string Style = WebFiles.ReportCss;

    /// <summary>@font-face of the embedded headings font (empty if the resource is missing: the page falls back to Segoe UI).</summary>
    private static readonly string FontFace = LoadFontFace();

    /// <summary>The headings font, for the pages of the graphical interface too.</summary>
    public static string FontFaceCss => FontFace;

    private static string LoadFontFace()
    {
        try
        {
            using var s = typeof(ReportWriter).Assembly.GetManifestResourceStream("PirataOne.woff2");
            if (s == null)
            {
                return "";
            }
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return "@font-face{font-family:'Pirata One';src:url(data:font/woff2;base64," + Convert.ToBase64String(ms.ToArray()) + ") format('woff2');font-display:swap}";
        }
        catch
        {
            return "";
        }
    }

    private const string ChestIcon = """<svg width="52" height="52" viewBox="0 0 56 56" aria-hidden="true"><rect x="6" y="20" width="44" height="28" rx="4" fill="#7a4a1e" stroke="#e7b440" stroke-width="3"/><path d="M6 26 Q28 4 50 26" fill="#965d27" stroke="#e7b440" stroke-width="3"/><rect x="24" y="24" width="8" height="10" rx="2" fill="#e7b440"/><line x1="6" y1="34" x2="50" y2="34" stroke="#e7b440" stroke-width="2"/></svg>""";
    private const string TeamIcon = """<svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><circle cx="9" cy="8" r="3.2" fill="none" stroke="#1f7f7a" stroke-width="2"/><path d="M3 20c0-3.5 2.7-6 6-6s6 2.5 6 6" fill="none" stroke="#1f7f7a" stroke-width="2"/><circle cx="17" cy="9" r="2.6" fill="none" stroke="#1f7f7a" stroke-width="2"/><path d="M16 14c3 0 5 2.2 5 5" fill="none" stroke="#1f7f7a" stroke-width="2"/></svg>""";
    private const string FlagIcon = """<svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" style="flex:none;margin-top:2px"><path d="M5 21V4M5 4h11l-2 4 2 4H5" fill="none" stroke="#ff8a6a" stroke-width="2" stroke-linejoin="round"/></svg>""";

    private static readonly Dictionary<string, string> KindColor = new()
    {
        [ChestKinds.Normal] = "#c9a24f",
        [ChestKinds.Rare] = "#2c7fb8",
        [ChestKinds.Buried] = "#8a5a2b",
        [ChestKinds.Extraction] = "#1f7f7a",
        [ChestKinds.PosterChest] = "#7a4fc2",
        [ChestKinds.Other] = "#9a8f7a",
    };

    public static string Report(Config config, TrackerData data, IReadOnlyList<Profile> profiles)
    {
        var progress = Progress;
        var matches = data.Matches.OrderByDescending(When).ToList();
        var totalChests = matches.Sum(m => m.ChestsOpened);
        // Shown as the total: counted chests + those added by hand. Averages and odds stay on the counted ones.
        var grandTotal = data.TotalChests;
        // The squad total is shown only when asked, with the switch above the tiles (it is inaccurate: teammates far from
        // the player are not in the replays).
        var teamChests = data.TeamChests;
        var avg = matches.Count > 0 ? (double)totalChests / matches.Count : 0;
        var best = matches.Count > 0 ? matches.Max(m => m.ChestsOpened) : 0;
        var treasures = matches.Sum(m => m.TreasureFinds.Count);
        var teamTreasures = matches.Sum(m => m.TeamTreasureFinds.Count);
        var session = matches.Where(IsThisSession).Sum(m => m.ChestsOpened);
        var player = matches.Select(m => m.PlayerName).FirstOrDefault(n => !string.IsNullOrEmpty(n)) ?? "";
        // Own treasures only: the team's are found with chests that are not counted here.
        var every = treasures > 0 ? (int)Math.Round((double)totalChests / treasures) : 0;

        // Days of the chart (local time or UTC, from the settings): the page script needs them to filter per day.
        var today = L.Shown(DateTime.UtcNow).Date;
        var days = Enumerable.Range(0, 30).Select(i => today.AddDays(i - 29)).ToList();
        var dayIndex = days.Select((d, i) => (d, i)).ToDictionary(x => x.d, x => x.i);
        // Position of each match in the list (newest first): the page script hides the rows beyond the chosen count.
        var order = matches.Select((m, i) => (m, i)).ToDictionary(x => x.m, x => x.i);

        var sb = new StringBuilder();
        var title = L.S("report.chest_counter");
        var updated = L.T(
            $"Mis à jour le {L.Shown(DateTime.UtcNow).ToString("dd/MM/yyyy", Fr)} à {L.Clock(L.Shown(DateTime.UtcNow), seconds: true)} · actualisation auto",
            $"Updated {L.Shown(DateTime.UtcNow).ToString("d MMM yyyy", Fr)} at {L.Clock(L.Shown(DateTime.UtcNow), seconds: true)} · auto refresh",
            $"Actualizado el {L.Shown(DateTime.UtcNow).ToString("dd/MM/yyyy", Fr)} a las {L.Clock(L.Shown(DateTime.UtcNow), seconds: true)} · actualización automática");
        // id: the page script rewrites the figures of the tiles it can recompute (match filter).
        string Tile(string value, string label, string? sub = null, string id = "", string subId = "") =>
            $"""<div class="tile"><div class="v num"{(id.Length > 0 ? $" id=\"v-{id}\"" : "")}>{value}</div><div class="l"{(id.Length > 0 ? $" id=\"l-{id}\"" : "")}>{label}</div>{(sub != null ? $"<div class=\"s\"{(subId.Length > 0 ? $" id=\"{subId}\"" : "")}>{sub}</div>" : "")}</div>""";

        // Match filter: chips above the tiles, then the per-match numbers the page script filters with.
        var filters = FilterBar(matches, days, dayIndex, data.ManualAdjust);

        sb.Append($"""
            <!doctype html><html lang="{L.Code}"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta http-equiv="refresh" content="{(progress != null ? 2 : 15)}">
            <title>{title}</title><style>{FontFace}{Style}</style></head><body data-showsquad="{(config.ShowSquadInReport ? 1 : 0)}" data-showteam="{(config.ShowTeamTreasuresInReport ? 1 : 0)}"><main>
            <header><div class="brand">{ChestIcon}<div><h1 class="pirate">{title}</h1>{(player.Length > 0 ? $"<div class=\"who\"><b>{H(player)}</b></div>" : "")}</div></div>
            <span class="muted" style="font-size:13px">{updated}</span></header>
            {LoadingCard(progress)}{NoticeCards()}{ProfilesLine(profiles, player)}
            {filters}
            <section class="tiles{(teamChests > 0 ? " hassquad" : "")}">
              <div class="tile hero" data-manual="{data.ManualAdjust}"><button type="button" class="editbtn" id="editchests" title="{H(L.S("report.edit_my_number_of_chests"))}" aria-label="{H(L.S("report.edit_my_number_of_chests"))}">{PencilIcon}</button><div class="k" id="k-total">{L.S("report.chests_in_total")}</div><div class="v num" id="v-total">{grandTotal.ToString("N0", Fr)}</div><div class="l"><span id="hero-sub">{L.F("report.opened_or_destroyed_by_you_0", session.ToString("N0", Fr))}</span>{(data.ManualAdjust != 0 ? "<br><span id=\"hero-manual\">" + L.F("report.of_them_added_by_hand", data.ManualAdjust.ToString("+#,0;-#,0", Fr)) + "</span>" : "")}</div></div>
              {(teamChests > 0 ? Tile((grandTotal + teamChests).ToString("N0", Fr), L.S("report.squad_total") + SquadInfo, L.F("report.you_0_by_your_teammates", teamChests.ToString("N0", Fr)), "squad", "squad-sub").Replace("<div class=\"tile\">", "<div class=\"tile squadtile\">") : "")}
              {Tile(matches.Count.ToString("N0", Fr), L.S("report.matches_analyzed"), id: "n")}
              {Tile(avg.ToString("0.0", Fr), L.S("report.chests_per_match"), id: "avg")}
              {Tile(best.ToString("N0", Fr), L.S("report.best_match"), id: "best")}              {Tile(treasures.ToString("N0", Fr), L.S("report.treasures_found_2"),
                  (every > 0 ? L.F("report.1_every_0_chests", every.ToString("N0", Fr)) : null)
                  + (teamTreasures > 0 ? (every > 0 ? "<br>" : "") + L.F("report.0_by_the_team_estimate", teamTreasures) : ""), "tre", "tre-sub")}
            </section>
            {(teamChests > 0 ? $"<div class=\"statsbar\">{Switch("showsquad", L.S("report.show_the_squad_total") + $" <span class=\"badge\">{L.S("report.inaccurate")}</span>")}</div>" : "")}
            """);

        // Last 30 days, one bar per day (the best day stands out).
        var perDay = days.Select(d => matches.Where(m => When(m).Date == d).Sum(m => m.ChestsOpened)).ToList();
        var max = Math.Max(1, perDay.Max());
        sb.Append($"<section><h2 class=\"pirate\">{L.S("report.chests_per_day")}</h2><div class=\"card chart\"><div class=\"bars\">");
        for (var i = 0; i < days.Count; i++)
        {
            var v = perDay[i];
            var h = (int)Math.Round(100.0 * v / max);
            var tip = $"{days[i].ToString(L.S("report.ddd_d_mmm"), Fr)}{L.S("report.text")}{L.C(v, "report.chest_4")}";
            var cls = v == 0 ? " zero" : v == max ? " top" : "";
            sb.Append($"<div class=\"col\" aria-label=\"{H(tip)}\"><span class=\"tip\" style=\"bottom:calc({Math.Max(h, 3)}% + 6px)\">{H(tip)}</span><div class=\"bar{cls}\" style=\"height:{h}%\"></div></div>");
        }
        var bestDay = perDay[perDay.IndexOf(perDay.Max())];
        var bestDate = days[perDay.IndexOf(perDay.Max())];
        sb.Append($"</div><div class=\"axis\"><span>{days[0].ToString(L.S("report.d_mmm"), Fr)}</span>"
            + (bestDay > 0 ? $"<span id=\"axis-best\">{L.S("report.best_day")} : {bestDate.ToString(L.S("report.d_mmm"), Fr)} · {L.C(bestDay, "report.chest_3")}</span>" : "")
            + $"<span>{L.S("report.today")}</span></div></div></section>");

        // Statistics (records, per mode), right after the chart: they follow the match filter, like the tiles above.
        sb.Append(ReportStats.Html(matches, config, DateTime.UtcNow));

        // By chest type (with the other interactions, not in the total) | where the player's treasures come from.
        var byKind = matches.SelectMany(m => m.Chests).GroupBy(c => ChestKinds.Canonical(c.Kind)).OrderByDescending(g => g.Count()).ToList();
        var kindMax = Math.Max(1, byKind.Count > 0 ? byKind.Max(g => g.Count()) : 1);
        var otherKinds = matches
            .SelectMany(m => m.OtherInteractions.Count > 0
                ? m.OtherInteractions
                : new Dictionary<string, int> { [ChestKinds.AmmoBox] = m.AmmoBoxesOpened, [ChestKinds.OtherContainer] = m.OtherContainersOpened })
            .GroupBy(kv => kv.Key)
            .Select(g => (Kind: g.Key, Count: g.Sum(kv => kv.Value)))
            .Where(x => x.Count > 0)
            .OrderByDescending(x => x.Count)
            .ToList();
        sb.Append($"<div class=\"two\"><section><h2 class=\"pirate\">{L.S("report.by_chest_type")}</h2><div class=\"card\"><table>");
        foreach (var g in byKind)
        {
            var color = KindColor.GetValueOrDefault(g.Key, "#9a8f7a");
            var w = Math.Max(2, (int)Math.Round(100.0 * g.Count() / kindMax));
            sb.Append($"<tr><td><span class=\"sw\" style=\"background:{color}\"></span>{H(L.Name(g.Key))}</td><td style=\"width:150px\"><span class=\"meter\"><i style=\"width:{w}%;background:{color}\"></i></span></td><td class=\"n num big\">{g.Count().ToString("N0", Fr)}</td></tr>");
        }
        var destroyedTotal = matches.Sum(m => m.Chests.Count(c => c.Destroyed));
        var notes = new List<string>();
        if (destroyedTotal > 0)
        {
            notes.Add(L.F("report.of_which_destroyed_broken_instead_of", destroyedTotal.ToString("N0", Fr)));
        }
        foreach (var (kind, count) in otherKinds)
        {
            sb.Append($"<tr class=\"items\"><td>{H(L.Name(kind))} {L.S("report.not_in_the_total")}</td><td></td><td class=\"n num\">{count.ToString("N0", Fr)}</td></tr>");
        }
        sb.Append("</table>");
        if (notes.Count > 0)
        {
            sb.Append($"<div class=\"items\" style=\"padding:10px 0 8px\">{string.Join(" · ", notes)}</div>");
        }
        sb.Append("</div></section>");

        var treasureRows = matches.SelectMany(m => m.TreasureFinds.Select(f => (m, f, Team: false))).ToList();
        var teamRows = matches.SelectMany(m => m.TeamTreasureFinds.Select(f => (m, f, Team: true))).ToList();
        sb.Append($"<section><h2 class=\"pirate\">{L.S("report.where_your_treasures_come_from")}</h2><div class=\"card\"><table>");
        if (treasureRows.Count == 0)
        {
            sb.Append($"<tr><td class=\"items\">{L.S("report.no_treasure_yet")}</td></tr>");
        }
        foreach (var g in treasureRows.GroupBy(r => r.f.SourceLabel).OrderByDescending(g => g.Count()))
        {
            var isChest = g.First().f.SourceIsChest;
            sb.Append(isChest
                ? $"<tr><td>{H(g.Key)}</td><td class=\"n num big\">{g.Count()}</td></tr>"
                : $"<tr class=\"unusual\"><td class=\"warn\">{H(g.Key)} <span style=\"font-size:12px\">· {L.S("report.low_reliability")}</span></td><td class=\"n num big warn\">{g.Count()}</td></tr>");
        }
        sb.Append("</table></div>");
        var unusual = treasureRows.Where(r => !r.f.SourceIsChest).ToList();
        if (unusual.Count > 0)
        {
            var count = L.C(unusual.Count, "report.treasure_2");
            sb.Append($"<div class=\"flag\">{FlagIcon}<span>" + L.F("report.b_obtained_other_than_from_a", count) + "</span></div>");
        }
        sb.Append("</section></div>");

        sb.Append(ChancesSection(grandTotal, matches, data.ManualEntries));
        sb.Append(SeenSection(matches, order));
        sb.Append(CollectionSection(matches, data.ObtainedIds));

        // Treasures: the player's own, then (hidden unless asked) those found by teammates, shared with the whole team.
        if (treasureRows.Count > 0 || teamRows.Count > 0)
        {
            var namesInfo = L.S("report.why_do_some_treasures_have_a");
            var teamSwitch = teamRows.Count > 0
                ? Switch("showteam", L.F("report.also_show_the_team_estimate", teamRows.Count))
                : "";
            sb.Append(FoldStart("treasures", $"{L.S("report.treasures_found")} · <span class=\"num\" id=\"tcount-treasures\">{treasures}</span>", open: false, Info(namesInfo), teamSwitch));
            sb.Append($"<div class=\"card\"><table id=\"t-treasures\"><tr><th>{L.S("report.match")}</th><th>{L.S("report.treasure")}</th><th>{L.S("report.obtained_at")}</th><th>{L.S("report.source")}</th><th>{L.S("report.by")}</th></tr>");
            foreach (var (m, f, team) in treasureRows.Concat(teamRows).OrderByDescending(r => When(r.m)).ThenBy(r => r.f.ObtainedAtSeconds ?? 0))
            {
                var when = f.ObtainedAtSeconds is float t ? (f.TimeExact ? Pretty.Clock(t) : $"{L.S("report.around")} {Pretty.Clock(t)}") : "?";
                string source;
                if (team && string.IsNullOrEmpty(f.Teammate))
                {
                    source = $"<span class=\"items\">{L.S("report.chest_out_of_your_sight")}</span>";
                }
                else if (!f.SourceIsChest)
                {
                    source = $"<span class=\"warn\">{H(f.SourceLabel)} · {L.S("report.low_reliability")}</span>";
                }
                else
                {
                    source = H(f.SourceLabel) + (f.SourceCertain ? "" : $" <span class=\"items\">({Pretty.Likely})</span>");
                }
                var who = !team ? L.S("report.you")
                    : TeamIcon + (string.IsNullOrEmpty(f.Teammate) ? L.S("report.a_teammate") : H(f.Teammate));
                var cls = team ? "r team" : f.SourceIsChest ? "r" : "r unusual";
                var stars = f.FromGoldenChest ? "<span class=\"gold\">★★</span>" : "<span class=\"star\">★</span>";
                sb.Append($"<tr class=\"{cls}\" data-i=\"{order[m]}\"><td class=\"nw num items\">{L.DateTimeShort(When(m))}</td><td>{stars} <b>{H(f.DisplayName)}</b></td><td class=\"nw num\">{when}</td><td>{source}</td><td class=\"by\">{who}</td></tr>");
            }
            sb.Append($"</table>{Pager("t-treasures")}</div>{FoldEnd}");
        }

        // Latest matches.
        sb.Append(FoldStart("matches", $"{L.S("report.latest_matches")} · <span class=\"num\" id=\"tcount-matches\">{matches.Count.ToString("N0", Fr)}</span>", open: false));
        sb.Append($"<div class=\"card\"><table id=\"t-matches\"><tr><th>{L.S("report.date")}</th><th>{L.S("report.mode")}</th><th>{L.S("report.placement")}</th><th style=\"text-align:right\">{L.S("report.chests_4")}</th>{(teamChests > 0 ? $"<th class=\"sq\" style=\"text-align:right\">{H(OverlayModel.SquadLabel)}</th>" : "")}<th>{L.S("report.treasure")}</th></tr>");
        foreach (var m in matches)
        {
            var treasure = string.Join("<br>", m.TreasureFinds.Select(f => $"<span class=\"{(f.FromGoldenChest ? "gold" : "star")}\">{(f.FromGoldenChest ? "★★" : "★")} {H(f.DisplayName)}</span>"))
                + string.Concat(m.TeamTreasureFinds.Select((f, i) => $"<span class=\"team\">{(i == 0 && m.TreasureFinds.Count == 0 ? "" : "<br>")}{TeamIcon} ★ {H(f.DisplayName)}</span>"));
            var win = m.Placement == 1;
            sb.Append($"<tr class=\"r\" data-i=\"{order[m]}\"><td class=\"nw num items\">{L.DateTimeShort(When(m))}</td><td>{H(Pretty.Playlist(m.Playlist))}</td><td class=\"nw num\"{(win ? " style=\"color:#b9821c;font-weight:700\"" : "")}>{H(Pretty.Placement(m))}</td><td class=\"n num big\">{m.ChestsOpened}{(m.VehicleChestsMissing ? $" <span class=\"warn\" title=\"{H(VehicleWarning)}\">⚠</span>" : "")}</td>{(teamChests > 0 ? $"<td class=\"n num sq\" title=\"{H(string.Join(", ", m.TeamChests.Where(x => x.Chests > 0).Select(x => $"{x.Name} {x.Chests}")))}\">{(m.TeamChests.Count > 0 ? "+" + m.TeamChestsOpened : "")}</td>" : "")}<td class=\"items\">{treasure}</td></tr>");
        }
        sb.Append($"</table>{Pager("t-matches")}</div>");
        var blind = matches.Count(m => m.VehicleChestsMissing);
        if (blind > 0)
        {
            sb.Append($"<div class=\"flag\">{FlagIcon}<span><b>⚠ {L.C(blind, "report.match_2")}</b> · {H(VehicleWarning)}</span></div>");
        }
        sb.Append(FoldEnd);

        // Page script: team rows shown or not, long tables folded ("show more"), treasures ticked as obtained.
        // Everything is remembered in this browser only (the page is rewritten every few seconds by the counter).
        var script = WebFiles.ReportJs;
        sb.Append(L.S("report.footer_counts_the_chests_you_opened"));
        sb.Append(script).Append("</main></body></html>");
        return sb.ToString();
    }

    /// <summary>
    /// Start of a section the player can fold: its title is a button (with a chevron), <paramref name="right"/> sits at the
    /// right of the title. The page remembers the state in the browser. Ends with <see cref="FoldEnd"/>.
    /// </summary>
    private static string FoldStart(string key, string title, bool open, string info = "", string right = "") =>
        $"""<section class="fold{(open ? "" : " closed")}" data-fold="{key}" data-open="{(open ? 1 : 0)}"><div class="head"><h2 class="pirate"><button type="button" class="foldbtn" aria-expanded="{(open ? "true" : "false")}"><span class="chev" aria-hidden="true"></span>{title}</button>{info}</h2>{right}</div><div class="foldbody">""";

    private const string FoldEnd = "</div></section>";

    /// <summary>A small pencil (edit), drawn with the current text color.</summary>
    public const string PencilIcon = """<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/></svg>""";

    /// <summary>A small on/off switch (same look as the settings of the counter's window).</summary>
    private static string Switch(string id, string label) =>
        $"""<label class="tsw"><input type="checkbox" id="{id}"><span class="trk" aria-hidden="true"></span><span>{label}</span></label>""";

    /// <summary>Folded table controls: the page shows the first rows, "show more" adds some, "show all" / "fold" (script).</summary>
    private static string Pager(string tableId) =>
        $"""<div class="pager" data-for="{tableId}" data-step="10" hidden><span class="count" data-fmt="{H(L.S("report.0_of_1"))}"></span><button type="button" class="more">{L.S("report.show_20_more")}</button><button type="button" class="all">{L.S("report.show_all")}</button><button type="button" class="less" hidden>{L.S("report.show_less")}</button></div>""";

    /// <summary>A small percentage with enough decimals to be meaningful (0.0064 %, 2.8 %, 63 %).</summary>
    private static string Percent(double p)
    {
        var v = p * 100;
        if (v >= 99.95)
        {
            // Would round to 100: at least once over many chests is never certain.
            var most = 99.9.ToString("F1", Fr);
            return L.Code == "en" ? $">{most}%" : $"> {most} %";
        }
        var decimals = v >= 10 ? 1 : v <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(-Math.Log10(v)) + 1, 1, 8);
        var text = v.ToString("F" + decimals, Fr);
        return L.Code == "en" ? text + "%" : text + " %";
    }

    private static string Info(string text) =>
        $"""<span class="info" tabindex="0" role="note" aria-label="{H(text)}">i<span class="infotip">{H(text)}</span></span>""";

    /// <summary>
    /// "Your chances": for each kind of treasure, the chance it already dropped at least once (1 − (1 − p)^n), with a
    /// word for it ("Very likely"). The kinds that change every week (gold outfit, vehicle and decal, pickaxe or back
    /// bling, jam track, loading screen) count the chests of the week shown only: a chest only gives that week's item.
    /// Pirate Shop Access and gizmos count every chest of the hunt. The weekly ones over the whole season and the way
    /// it is computed are in two folded parts at the bottom.
    /// </summary>
    private static string ChancesSection(int chests, IReadOnlyList<MatchRecord> matches, IReadOnlyList<ManualEntry> manualEntries)
    {
        var now = DateTime.UtcNow;
        if (now >= TreasureCatalog.Weeks[^1].To.AddDays(14))
        {
            return ""; // the hunt is over: odds and prizes no longer apply
        }

        var sb = new StringBuilder();
        static DateTime Start(MatchRecord m) => DateTime.SpecifyKind(m.MatchStartUtc ?? m.AnalyzedAtUtc, DateTimeKind.Utc).ToUniversalTime();
        // When each counted chest was opened (UTC): a chest of a Treasure Hour counts with the boosted odds.
        var chestTimes = matches.SelectMany(m => m.Chests.Select(c => Start(m).AddSeconds(c.TimeSeconds))).ToList();
        // Chests opened before the treasure hunt could not give a treasure.
        var huntStart = TreasureCatalog.HuntStart;
        var huntEnd = TreasureCatalog.Weeks[^1].To;
        var huntTimes = chestTimes.Where(t => t >= huntStart).OrderBy(t => t).ToList();
        // Added by hand (the pencil): no date, so normal odds, and in a week only when the player ticked "Opened this
        // week" (they are in the season too). A negative adjustment removes chests from the season (its boosts are then
        // unknown).
        var manual = chests - chestTimes.Count;
        var seasonChests = Math.Max(0, huntTimes.Count + manual);
        var week = TreasureCatalog.ShownWeek(now);
        var weekTimes = week == null ? new List<DateTime>() : huntTimes.Where(t => t >= week.From && t < week.To).ToList();
        var weekManual = week == null ? 0 : Math.Max(0, manualEntries.Where(e => e.WeekFromUtc == week.From).Sum(e => e.Chests));
        var weekChests = weekTimes.Count + weekManual;
        var boosted = huntTimes.Count(t => TreasureCatalog.Boost(TreasureCatalog.GoldOutfit, t) > 1);

        Chance Season(TreasureOdds odds) => manual >= 0
            ? Chance.Of(odds, huntTimes, manual)
            : Chance.Of(odds, Array.Empty<DateTime>(), seasonChests);
        Chance Week(TreasureOdds odds) => Chance.Of(odds, weekTimes, weekManual);
        Chance Shown(TreasureOdds odds) => odds.Weekly ? Week(odds) : Season(odds);
        TreasureOdds Odds(string kind) => TreasureCatalog.Odds.First(o => o.Kind == kind);
        TreasurePrize? PrizeOf(string kind) => week?.Prizes.FirstOrDefault(p => p.Kind == kind);

        // Pace: chests per day this week (from its second day), else over the hunt. Used to project the chance at the
        // end of the week (or of the hunt) if the player keeps going like this, with the normal odds.
        static double PerDay(int count, DateTime from, DateTime to) => (to - from).TotalDays is var d && d >= 1 ? count / d : 0;
        var seasonPace = huntTimes.Count > 0 ? PerDay(huntTimes.Count, huntTimes[0], now) : 0;
        var weekPace = week != null ? PerDay(weekChests, week.From, now) : 0;
        if (weekPace <= 0)
        {
            weekPace = seasonPace;
        }
        string Projection(TreasureOdds odds, Chance c, bool weekly)
        {
            var end = weekly ? week?.To ?? now : huntEnd;
            var pace = weekly ? weekPace : seasonPace;
            // Only while it is still in doubt: a projection of ">99.9%" says nothing.
            if (pace <= 0 || now >= end || c.P >= 0.75)
            {
                return "";
            }
            var log = c.LogNever + pace * (end - now).TotalDays * double.LogP1(-1.0 / odds.OneIn);
            var p = PercentHtml(new Chance(-double.ExpM1(log), log, 0, 0));
            return weekly
                ? L.F("report.by_the_end_of_the_week", p)
                : L.F("report.by_the_end_of_the_hunt", p);
        }

        // Gizmos: treasures that did not come from a golden chest (the others are counted by the collection).
        var gizmoTimes = matches.SelectMany(m => m.TreasureFinds.Where(f => !f.FromGoldenChest).Select(f => Start(m).AddSeconds(f.ObtainedAtSeconds ?? 0)))
            .Where(t => t >= huntStart).OrderBy(t => t).ToList();

        string Tag(bool weekly) => weekly
            ? $"<span class=\"tag weekly\">{L.S("report.weekly")}</span>"
            : $"<span class=\"tag season\">{L.S("report.season")}</span>";
        string Chip(double p)
        {
            var (cls, text) = Verdict(p);
            return $"<span class=\"vchip {cls}\">{text}</span>";
        }
        string Bar(double p) => $"<span class=\"cbar\"><i class=\"{Verdict(p).Cls}\" style=\"width:{Math.Clamp(p * 100, 0.8, 100).ToString("F1", CultureInfo.InvariantCulture)}%\"></i></span>";
        string Img(TreasurePrize? prize, string cls) => TreasureImages.Src(prize?.Image) is { } src ? $"<img class=\"{cls}\" src=\"{H(src)}\" alt=\"\" onerror=\"this.style.visibility='hidden'\">" : "";
        string OneIn(int n) => L.F("report.1_in_0", n.ToString("N0", Fr));
        string N(int n) => n.ToString("N0", Fr);
        string GotBadge() => $"<span class=\"gotbadge\">✓ {L.S("report.got_it")}</span>";

        var info = L.S("report.the_chance_each_treasure_has_already");
        sb.Append(FoldStart("chances", L.S("report.your_chances"), open: true, Info(info)));
        sb.Append(TreasureHourBanner());
        sb.Append($"<p class=\"ch-intro\">{L.S("report.every_chest_is_a_fresh_roll")}</p>");

        // ---- The two rarest: the gold outfit of the week and Pirate Shop Access (all season).
        string Card(string kind)
        {
            var odds = Odds(kind);
            var weekly = odds.Weekly;
            var c = Shown(odds);
            var prize = weekly ? PrizeOf(kind) : TreasureCatalog.PirateShopAccess;
            var items = prize?.Id ?? "";
            var name = weekly ? prize?.Name ?? TreasureCatalog.KindName(kind) : L.S("report.lasts_all_season");
            var about = c.P > 0 && c.P < 0.5 ? " · " + L.F("report.about_1_in", N((int)Math.Round(1 / c.P))) : "";
            var scope = weekly
                ? L.S("report.chance_it_dropped_for_you_this_2")
                : L.S("report.chance_it_dropped_for_you_this");
            var line = L.T($"Chaque coffre : {OneIn(odds.OneIn)} · {N(c.Chests)} coffres {(weekly ? "cette semaine" : "cette saison")}",
                $"Each chest: {OneIn(odds.OneIn)} · {N(c.Chests)} chests {(weekly ? "this week" : "this season")}",
                $"Cada cofre: {OneIn(odds.OneIn)} · {N(c.Chests)} cofres {(weekly ? "esta semana" : "esta temporada")}");
            var extra = new StringBuilder();
            if (weekly)
            {
                var s = Season(odds);
                extra.Append($"<div class=\"cfoot\">{L.F("report.all_weeks_combined_b_b_over", PercentHtml(s), N(s.Chests))}</div>");
                if (week != null && now < week.To)
                {
                    extra.Append($"<div class=\"cfoot\">{L.S("report.this_outfit_leaves_in")} <b>{Countdown(week.To)}</b></div>");
                }
            }
            else
            {
                var half = TreasureCatalog.ChestsFor(odds.OneIn, 0.5);
                var progress = Math.Clamp(c.Chests * 100.0 / half, 0.8, 100).ToString("F1", CultureInfo.InvariantCulture);
                extra.Append($"<div class=\"halfway\"><div class=\"hrow\"><span>{L.S("report.halfway_to_a_50_50_chance")}</span><span><b>{N(c.Chests)}</b> / {N((int)Math.Min(int.MaxValue, half))} {L.S("report.chests_3")}</span></div><span class=\"cbar wide\"><i class=\"gold\" style=\"width:{progress}%\"></i></span></div>");
            }
            var projection = Projection(odds, c, weekly);
            if (projection.Length > 0)
            {
                extra.Append($"<div class=\"cfoot\">{projection}</div>");
            }
            return $"""
                <div class="hcard" data-items="{items}" data-kind="{kind}" data-p="{c.P.ToString("R", CultureInfo.InvariantCulture)}">
                <div class="htop">{Img(prize, "cthumb")}<div class="hname"><div class="k">{H(TreasureCatalog.KindName(kind))}<span class="boost" hidden></span></div><div class="ciname">{H(name)}</div></div>{Tag(weekly)}{GotBadge()}</div>
                <div class="hval"><span class="big num">{PercentHtml(c)}</span>{Chip(c.P)}</div>
                <div class="hexp">{scope}{about}</div>
                <div class="s sline">{line}</div>{extra}</div>
                """;
        }
        sb.Append("<div class=\"chances2\">");
        sb.Append(Card(TreasureCatalog.GoldOutfit));
        sb.Append(Card(TreasureCatalog.PirateShop));
        sb.Append("</div>");

        // ---- Tables: the weekly treasures (this week's items), then the season ones. Same columns, same widths.
        var head = $"<tr><th>{L.S("report.treasure")}</th><th class=\"r\">{L.S("report.each_chest_2")}</th><th>{L.S("report.chance_you_ve_had_it")}</th><th class=\"r\">{L.S("report.expected")}</th></tr>";
        string Row(TreasureOdds odds, string note)
        {
            var c = Shown(odds);
            var prize = odds.Weekly ? PrizeOf(odds.Kind) : null;
            var name = prize != null ? $"<span class=\"iname\">{H(prize.Name)}</span>" : "";
            var projection = odds.Weekly ? Projection(odds, c, weekly: true) : "";
            var below = string.Join("", new[] { note, projection }.Where(x => x.Length > 0).Select(x => $"<span class=\"iname\">{x}</span>"));
            return $"<tr data-kind=\"{odds.Kind}\"{(prize != null ? $" data-items=\"{prize.Id}\"" : "")}><td><div class=\"tflex\">{Img(prize, "thumb")}<div><div class=\"tk\">{H(TreasureCatalog.KindName(odds.Kind))}<span class=\"boost\" hidden></span>{GotBadge()}</div>{name}<span class=\"iname mo\">{OneIn(odds.OneIn)} {L.S("report.each_chest")}</span>{below}</div></div></td>"
                + $"<td class=\"n pc\">{OneIn(odds.OneIn)}</td><td class=\"tchance\"><div class=\"tcv\">{Chip(c.P)}<b>{PercentHtml(c)}</b></div>{Bar(c.P)}</td><td class=\"n\">{Expected(c.Average)}</td></tr>";
        }

        if (week != null)
        {
            var leaves = now < week.To
                ? $" · {L.S("report.leaves")} {TimeEl(week.To, "dayTime")}</div></div><div class=\"cdbox\"><span class=\"cdl\">{L.S("report.leaves_in")}</span>{Countdown(week.To)}</div></div>"
                : "</div></div></div>";
            sb.Append($"<div class=\"cgroup\"><div class=\"ghead\">{Tag(true)}<div><div class=\"gt\">{L.S("report.week")} {week.Number} · {H(week.Title)}</div><div class=\"gs\"><b>{L.C(weekChests, "report.chest_3")}</b> {L.S("report.this_week")}{(weekManual > 0 ? L.F("report.including_added_by_hand", N(weekManual)) : "")}{leaves}");
            sb.Append($"<div class=\"card tcard\"><table class=\"ctable\">{head}");
            foreach (var odds in TreasureCatalog.Odds.Where(o => o.Weekly && o.Kind != TreasureCatalog.GoldOutfit))
            {
                sb.Append(Row(odds, ""));
            }
            sb.Append("</table></div></div>");
        }

        var byHand = manual > 0 ? L.F("report.including_added_by_hand", N(manual)) : "";
        sb.Append($"<div class=\"cgroup\"><div class=\"ghead\">{Tag(false)}<div><div class=\"gt\">{L.S("report.all_season")}</div><div class=\"gs\"><b>{L.C(seasonChests, "report.chest_3")}</b> {L.S("report.since_the_hunt_started")} ({TimeEl(huntStart, "date")}){byHand}</div></div></div>");
        sb.Append($"<div class=\"card tcard\"><table class=\"ctable\">{head}");
        foreach (var odds in TreasureCatalog.Odds.Where(o => !o.Weekly && o.Kind != TreasureCatalog.PirateShop))
        {
            var note = "";
            if (odds.Kind == TreasureCatalog.Gizmo && gizmoTimes.Count > 0)
            {
                var since = huntTimes.Count(t => t > gizmoTimes[^1]);
                note = L.T($"Tu en as trouvé {N(gizmoTimes.Count)} · le dernier il y a {L.C(since, "report.text_3")}",
                    $"You found {N(gizmoTimes.Count)} · last one {L.C(since, "report.chest_2")} ago",
                    $"Has encontrado {N(gizmoTimes.Count)} · el último hace {L.C(since, "report.text_2")}");
            }
            sb.Append(Row(odds, note));
        }
        sb.Append("</table></div></div>");

        // ---- Folded: the weekly treasures over the whole season, and how it is computed.
        sb.Append($"<details class=\"cmore\"><summary>{L.S("report.weekly_treasures_all_weeks_combined")}</summary>");
        sb.Append($"<p>{L.F("report.the_chance_you_ve_had_at", N(seasonChests))}</p>");
        sb.Append($"<div class=\"card tcard\"><table class=\"ctable mini\"><tr><th>{L.S("report.treasure")}</th><th class=\"r\">{L.S("report.chance")}</th><th class=\"r\">{L.S("report.expected")}</th></tr>");
        foreach (var odds in TreasureCatalog.Odds.Where(o => o.Weekly))
        {
            var s = Season(odds);
            sb.Append($"<tr><td>{H(TreasureCatalog.KindName(odds.Kind))}</td><td class=\"n\">{PercentHtml(s)}</td><td class=\"n\">{Expected(s.Average)}</td></tr>");
        }
        sb.Append("</table></div></details>");

        var hours = NextRegularHours(now);
        var hoursText = hours.Count > 0
            ? L.T($" Elles ont lieu chaque {string.Join(" et ", hours.Select(h => TimeEl(h, "weekdayTime")))}, pendant 2 heures.", $" They run every {string.Join(" and ", hours.Select(h => TimeEl(h, "weekdayTime")))}, for 2 hours.", $" Son cada {string.Join(" y ", hours.Select(h => TimeEl(h, "weekdayTime")))}, durante 2 horas.")
            : "";
        string Link(string url, string text) => $"<a href=\"{H(url)}\" target=\"_blank\" rel=\"noopener\">{H(text)}</a>";
        sb.Append($"<details class=\"cmore\"><summary>{L.S("report.how_is_this_calculated")}</summary><ul>");
        sb.Append(L.F("report.li_b_each_chest_is_independent", OneIn(Odds(TreasureCatalog.LoadingScreen).OneIn), hoursText, N(boosted), Link(TreasureCatalog.OddsSource, "Epic Games (Fortnite Status)"), Link(TreasureCatalog.HoursSource, "fortnite.bot")));
        sb.Append($"</ul></details>{FoldEnd}");
        return sb.ToString();
    }

    /// <summary>A word for a chance, and its color class.</summary>
    private static (string Cls, string Text) Verdict(double p) => (p * 100) switch
    {
        >= 99.95 => ("certain", L.S("report.almost_certain")),
        >= 95 => ("vlikely", L.S("report.very_likely")),
        >= 75 => ("likely", L.S("report.likely")),
        >= 25 => ("possible", L.S("report.maybe")),
        >= 5 => ("unlikely", L.S("report.unlikely")),
        _ => ("vunlikely", L.S("report.very_unlikely")),
    };

    /// <summary>How many on average ("≈ 4.3", "&lt; 0.1").</summary>
    private static string Expected(double average) => average < 0.05
        ? "&lt; " + 0.1.ToString("N1", Fr)
        : "≈ " + average.ToString(average >= 10 ? "N0" : "N1", Fr);

    /// <summary>A live countdown to a moment (drawn by the Treasure Hour script, every second).</summary>
    private static string Countdown(DateTime utc) => $"<span class=\"cd\" data-end=\"{utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\"></span>";

    /// <summary>
    /// A moment in local time or UTC (Settings), with both in the tooltip. Formats: "dayTime" (Sunday, Nov 15, 6:00
    /// AM), "weekdayTime" (Saturday 11:00 AM), "date" (November 1).
    /// </summary>
    private static string TimeEl(DateTime utc, string format)
    {
        var shown = L.Shown(utc);
        var text = format switch
        {
            "date" => shown.ToString(L.S("report.mmmm_d"), Fr),
            "weekdayTime" => shown.ToString("dddd ", Fr) + L.Clock(shown),
            _ => shown.ToString(L.S("report.dddd_mmm_d"), Fr) + L.Clock(shown),
        };
        var local = utc.ToLocalTime();
        var tip = $"{local.ToString("D", Fr)}, {local.ToString(L.TimePattern(), Fr)} ({L.LocalOffset}) · {utc.ToString("D", Fr)}, {utc.ToString(L.TimePattern(), Fr)} UTC";
        return $"<time datetime=\"{utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\" title=\"{H(tip)}\">{H(text)}</time>";
    }

    /// <summary>The next regular Treasure Hours (Saturday 19:00 and Sunday 02:00 UTC), for the explanation.</summary>
    private static List<DateTime> NextRegularHours(DateTime now)
    {
        DateTime Next(DayOfWeek day, int hour)
        {
            var t = new DateTime(now.Year, now.Month, now.Day, hour, 0, 0, DateTimeKind.Utc).AddDays(((int)day - (int)now.DayOfWeek + 7) % 7);
            return t.AddHours(2) > now ? t : t.AddDays(7);
        }
        return new[] { Next(DayOfWeek.Saturday, 19), Next(DayOfWeek.Sunday, 2) }.OrderBy(t => t).ToList();
    }

    /// <summary>A chance of "at least once" and what it is based on.</summary>
    /// <param name="P">Chance of at least once (rounds to exactly 1 for the common kinds).</param>
    /// <param name="LogNever">Natural log of the chance of never: still exact when <paramref name="P"/> is 1.</param>
    /// <param name="Average">How many of them on average.</param>
    /// <param name="Chests">Chests counted.</param>
    private readonly record struct Chance(double P, double LogNever, double Average, int Chests)
    {
        public static Chance Of(TreasureOdds odds, IReadOnlyCollection<DateTime> times, long plain)
        {
            var log = TreasureCatalog.LogNever(odds, times, plain);
            return new Chance(-double.ExpM1(log), log, TreasureCatalog.Expected(odds, times, plain), (int)(times.Count + Math.Max(0, plain)));
        }
    }

    /// <summary>
    /// A chance as text, never "100%": at least once over many chests is never certain. Close to it, the exact gap is
    /// in the tooltip ("never had it: 1 chance in 5.2 × 10²⁷").
    /// </summary>
    private static string PercentHtml(Chance c)
    {
        var text = Percent(c.P);
        if (c.P * 100 < 99.95)
        {
            return text;
        }
        var x = OneInHuge(c.LogNever);
        var never = L.F("report.never_had_it_1_chance_in", x);
        return $"<span title=\"{H(never)}\">{text}</span>";
    }

    /// <summary>"1 in X" from the log of a tiny chance: X written plainly up to a billion, then as a power of ten.</summary>
    private static string OneInHuge(double logChance)
    {
        var log10 = -logChance / Math.Log(10);
        if (log10 < 9)
        {
            return Math.Round(Math.Exp(-logChance)).ToString("N0", Fr);
        }
        var exp = (int)Math.Floor(log10);
        var mantissa = Math.Pow(10, log10 - exp);
        const string sup = "⁰¹²³⁴⁵⁶⁷⁸⁹";
        return $"{mantissa.ToString("F1", Fr)} × 10{string.Concat(exp.ToString(CultureInfo.InvariantCulture).Select(d => sup[d - '0']))}";
    }

    /// <summary>The collection of this season's treasures, to tick what was obtained (folded by default).</summary>
    private static string CollectionSection(IReadOnlyList<MatchRecord> matches, IReadOnlyList<string> obtained)
    {
        var now = DateTime.UtcNow;
        if (now >= TreasureCatalog.Weeks[^1].To.AddDays(14))
        {
            return ""; // the hunt is over
        }
        var sb = new StringBuilder();
        // Golden chests seen in the replays tick their prize by themselves.
        var ticked = obtained.ToHashSet();
        // A teammate's treasure is the player's too (the hunt gives it to the whole team).
        var seen = matches.SelectMany(m => m.TreasureFinds.Concat(m.TeamTreasureFinds)).Select(f => f.PrizeId).Where(id => id != null).Select(id => id!.ToLowerInvariant()).ToHashSet();
        string Prize(TreasurePrize p)
        {
            var auto = p.PrizeIds.Any(id => seen.Contains(id.ToLowerInvariant()));
            var saved = !auto && ticked.Contains(p.Id);
            var src = TreasureImages.Src(p.Image);
            var img = src != null ? $"""<img src="{H(src)}" alt="" loading="lazy" onerror="this.remove()">""" : "";
            return $"""<label class="prize{(auto ? " got" : "")}"><input type="checkbox" data-prize="{p.Id}"{(auto ? $" checked data-auto=\"1\" onclick=\"return false\" title=\"{H(L.S("report.ticked_by_itself_seen_in_your"))}\"" : saved ? " checked data-saved=\"1\"" : "")}><span class="pimg">{img}</span><span class="pn">{H(p.Name)}</span><span class="pk">{H(TreasureCatalog.KindName(p.Kind))}{(auto ? " · " + L.S("report.seen_in_your_replays") : "")}</span></label>""";
        }
        var collectionInfo = L.S("report.tick_what_you_already_obtained_it");
        sb.Append(FoldStart("collection", $"{L.S("report.your_collection")} · <span class=\"num\" id=\"colcount\"></span>", open: false, Info(collectionInfo)));
        sb.Append("<div class=\"card collection\">");
        sb.Append($"<div class=\"wk\"><div class=\"wt\">{L.S("report.all_season")}</div><div class=\"prizes\">{Prize(TreasureCatalog.PirateShopAccess)}</div></div>");
        foreach (var week in TreasureCatalog.Weeks)
        {
            var current = now >= week.From && now < week.To;
            var dates = $"{ShortWhen(week.From)} – {ShortWhen(week.To)}";
            sb.Append($"<div class=\"wk{(current ? " now" : "")}\"><div class=\"wt\">{L.S("report.week")} {week.Number} · {H(week.Title)} <span class=\"items\">{dates}{(current ? " · " + L.S("report.this_week") : "")}</span></div>");
            sb.Append(week.Prizes.Count > 0
                ? $"<div class=\"prizes\">{string.Concat(week.Prizes.Select(Prize))}</div></div>"
                : $"<div class=\"items\" style=\"padding:4px 0 8px\">{L.S("report.prizes_not_revealed_yet_they_will")}</div></div>");
        }
        sb.Append("</div>").Append(FoldEnd);
        return sb.ToString();
    }

    /// <summary>
    /// The Treasure Hour banner: drawn by the page script from the schedule, against the clock of the PC, so that it
    /// switches by itself when an hour starts or ends ("live now, until 22:00 · ends in 37m" / "next one: Saturday
    /// 20:00 · in 2d 4h"). Times follow the settings (local time or UTC, 12 or 24 h).
    /// The same script draws every countdown of the page (<see cref="Countdown"/>) each second.
    /// </summary>
    private static string TreasureHourBanner()
    {
        var hours = TreasureCatalog.TreasureHours.Select(h => new
        {
            s = new DateTimeOffset(h.StartUtc).ToUnixTimeMilliseconds(),
            e = new DateTimeOffset(h.EndUtc).ToUnixTimeMilliseconds(),
            b = h.Boosts.ToDictionary(kv => kv.Key, kv => kv.Value),
            c = h.Confirmed,
        });
        var odds = TreasureCatalog.Odds.ToDictionary(o => o.Kind, o => o.OneIn);
        var names = new Dictionary<string, string>
        {
            [TreasureCatalog.GoldOutfit] = TreasureCatalog.KindName(TreasureCatalog.GoldOutfit),
            [TreasureCatalog.PirateShop] = TreasureCatalog.KindName(TreasureCatalog.PirateShop),
            [TreasureCatalog.VehicleDecal] = TreasureCatalog.KindName(TreasureCatalog.VehicleDecal),
        };
        var text = new
        {
            live = L.S("report.treasure_hour_live_now_until_0"),
            next = L.S("report.next_treasure_hour_0"),
            endsIn = L.S("report.ends_in_0"),
            startsIn = L.S("report.in_0"),
            expected = L.S("report.expected_not_announced_yet"),
            perChest = L.S("report.1_in_0_per_chest"),
            oneIn = L.S("report.1_in_0"),
            boostPerChest = L.S("report.1_in_0_per_chest_during"),
            boostHalf = L.S("report.one_chance_in_two_within_0"),
            units = L.S("report.d_h_m_s").Split(' '),
            now = L.S("report.now"),
            locale = L.Culture.Name,
        };
        // Time settings: UTC or local time, 12- or 24-hour clock (the same as the times written by the counter).
        var clock = new { utc = L.UtcTimes, h12 = !L.Clock24 };
        // The default encoder escapes < > & as <...: the JSON cannot close the <script> element it sits in.
        var json = System.Text.Json.JsonSerializer.Serialize(new { hours, odds, names, text, clock });
        return $$"""
            <div class="thour" id="thour" hidden></div>
            <script type="application/json" id="thdata">{{json}}</script>
            <script>(function(){
            var d=JSON.parse(document.getElementById('thdata').textContent),el=document.getElementById('thour');
            function f(n){return Math.round(n).toLocaleString(d.text.locale)}
            function t(ms,withDay){var o=withDay?{weekday:'long',day:'numeric',month:'short',hour:'numeric',minute:'2-digit'}:{hour:'numeric',minute:'2-digit'};o.hour12=d.clock.h12;if(d.clock.utc)o.timeZone='UTC';return new Date(ms).toLocaleString(d.text.locale,o)+(d.clock.utc?' UTC':'')}
            function iso(ms){return new Date(ms).toISOString().slice(0,19)+'Z'}
            function cd(ms){return '<span class="cd" data-end="'+iso(ms)+'"></span>'}
            function boosts(h,live){return Object.keys(h.b).map(function(k){return '<span><b>'+d.names[k]+' ×'+h.b[k].toLocaleString(d.text.locale)+'</b>'+(live?' · '+d.text.perChest.replace('{0}',f(d.odds[k]/h.b[k])):'')+'</span>'}).join('')}
            function draw(){
              var now=Date.now(),cur=d.hours.filter(function(h){return now>=h.s&&now<h.e})[0],nxt=d.hours.filter(function(h){return h.s>now}).sort(function(a,b){return a.s-b.s})[0];
              if(cur){el.className='thour live';el.innerHTML='<div class="tt">⚡ '+d.text.live.replace('{0}',t(cur.e,false))+' · '+d.text.endsIn.replace('{0}',cd(cur.e))+'</div><div class="tb">'+boosts(cur,true)+'</div>';el.hidden=false}
              else if(nxt){el.className='thour';el.innerHTML='<div class="tt">'+d.text.next.replace('{0}',t(nxt.s,true))+' · '+d.text.startsIn.replace('{0}',cd(nxt.s))+(nxt.c?'':' <span class="exp">('+d.text.expected+')</span>')+'</div><div class="tb">'+boosts(nxt,false)+'</div>';el.hidden=false}
              else el.hidden=true;
              boost(cur);tick();
            }
            // During a Treasure Hour, the odds of the boosted kinds (cards and table) show the boosted rate, in orange.
            function boost(cur){
              [].forEach.call(document.querySelectorAll('[data-kind]'),function(x){
                var k=x.getAttribute('data-kind'),b=cur&&cur.b[k]>1?cur.b[k]:0,badge=x.querySelector('.boost'),line=x.querySelector('.sline'),pc=x.querySelector('.pc');
                x.classList.toggle('boosted',!!b);
                if(badge){badge.hidden=!b;badge.textContent=b?'⚡ ×'+b.toLocaleString(d.text.locale):''}
                if(line){
                  if(!line.hasAttribute('data-n'))line.setAttribute('data-n',line.innerHTML);
                  if(b){var one=d.odds[k]/b,p=+x.getAttribute('data-p'),s=d.text.boostPerChest.replace('{0}',f(one));
                    if(p<0.5)s+=d.text.boostHalf.replace('{0}',f(Math.ceil(Math.log(0.5/(1-p))/Math.log(1-1/one))));
                    line.innerHTML='<span class="boostv">'+s+'</span>'}
                  else line.innerHTML=line.getAttribute('data-n');
                }
                if(pc){if(!pc.hasAttribute('data-n'))pc.setAttribute('data-n',pc.innerHTML);pc.innerHTML=b?'<span class="boostv">'+d.text.oneIn.replace('{0}',f(d.odds[k]/b))+'</span>':pc.getAttribute('data-n')}
              });
            }
            // Every countdown of the page: "3d 11h 58m", with seconds in the last hour, orange in the last day.
            function tick(){
              var now=Date.now(),u=d.text.units;
              [].forEach.call(document.querySelectorAll('.cd'),function(x){
                var ms=new Date(x.getAttribute('data-end'))-now;
                if(ms<=0){x.textContent=d.text.now;x.classList.add('done');return}
                var s=Math.floor(ms/1000),dd=Math.floor(s/86400),h=Math.floor(s%86400/3600),m=Math.floor(s%3600/60),sec=s%60;
                x.textContent=dd>0?dd+u[0]+' '+h+u[1]+' '+m+u[2]:h>0?h+u[1]+' '+m+u[2]+' '+sec+u[3]:m+u[2]+' '+sec+u[3];
                x.classList.toggle('soon',ms<86400000);
              });
            }
            draw();document.addEventListener('DOMContentLoaded',draw);setInterval(draw,30000);setInterval(tick,1000);
            })();</script>
            """;
    }

    /// <summary>
    /// The rarest treasures (Pirate Shop Access, gold outfits) that other players got in the player's matches, from
    /// golden chests opened within reach of the replay. Experimental: always shown, even empty, to be checked with
    /// friends before it is trusted.
    /// </summary>
    private static string SeenSection(IReadOnlyList<MatchRecord> matches, IReadOnlyDictionary<MatchRecord, int> order)
    {
        var rows = matches
            .SelectMany(m => m.SeenPrizes.Select(s => (m, s, Prize: TreasureCatalog.Find(s.PrizeId))))
            .Where(r => r.Prize?.Kind is TreasureCatalog.PirateShop or TreasureCatalog.GoldOutfit)
            .OrderByDescending(r => When(r.m)).ThenBy(r => r.s.TimeSeconds)
            .ToList();
        var info = L.S("report.a_golden_chest_is_sent_to");
        var sb = new StringBuilder();
        sb.Append(FoldStart("seen", $"{L.S("report.they_got_it_in_your_matches")} · <span class=\"num\" id=\"tcount-seen\">{rows.Count}</span>", open: false,
            $" <span class=\"exper\">{L.S("report.experimental")}</span>{Info(info)}"));
        sb.Append("<div class=\"card\">");
        if (rows.Count == 0)
        {
            sb.Append($"<p class=\"items\" style=\"margin:8px 0\">{L.S("report.none_yet_when_a_player_within")}</p></div>{FoldEnd}");
            return sb.ToString();
        }
        sb.Append($"<table id=\"t-seen\"><tr><th>{L.S("report.match")}</th><th>{L.S("report.player")}</th><th>{L.S("report.treasure")}</th><th>{L.S("report.time")}</th></tr>");
        foreach (var (m, s, prize) in rows)
        {
            var name = prize!.Kind == TreasureCatalog.PirateShop ? TreasureCatalog.KindName(prize.Kind) : prize.Name;
            sb.Append($"<tr class=\"r\" data-i=\"{order[m]}\"><td class=\"nw num items\">{L.DateTimeShort(When(m))}</td><td><b>{H(s.Player)}</b></td><td><span class=\"gold\">★★</span> {H(name)}</td><td class=\"nw num\">{Pretty.Clock(s.TimeSeconds)}</td></tr>");
        }
        sb.Append($"</table>{Pager("t-seen")}</div>{FoldEnd}");
        return sb.ToString();
    }

    /// <summary>"i" next to the squad total: why the teammates' count is lower than what they really opened.</summary>
    private static string SquadInfo
    {
        get
        {
            var text = L.S("report.why_is_this_number_low_it");
            return $"""<span class="info" tabindex="0" role="note" aria-label="{H(text)}">i<span class="infotip">{H(text)}</span></span>""";
        }
    }

    private static string VehicleWarning => L.S("report.fortnite_did_not_record_what_your");

    /// <summary>
    /// The match filter: chips choosing how many of the latest matches the figures cover (last match, 3, 5, 10, 20,
    /// 50, all), then the per-match numbers the page script recomputes the tiles, the chart and the match tables with.
    /// With JavaScript off, every chip is inactive and the page shows all matches, as without the filter.
    /// </summary>
    private static string FilterBar(IReadOnlyList<MatchRecord> matches, IReadOnlyList<DateTime> days,
        IReadOnlyDictionary<DateTime, int> dayIndex, int manualAdjust)
    {
        var label = L.S("report.matches_included");
        var chips = new (int N, string Text)[]
        {
            (1, L.S("report.last_match")),
            (3, "3"),
            (5, "5"),
            (10, "10"),
            (20, "20"),
            (50, "50"),
            (0, L.S("report.all")),
        };
        var sb = new StringBuilder();
        sb.Append($"""<div id="filters" class="filters" role="group" aria-label="{H(label)}"><span class="muted">{H(label)} :</span>""");
        foreach (var (n, text) in chips)
        {
            sb.Append($"""<button type="button" class="chip" data-n="{n.ToString(CultureInfo.InvariantCulture)}" aria-pressed="false">{H(text)}</button>""");
        }
        sb.Append("</div>");
        // Numbers, dates and flags already in the report only: chests, squad chests, treasures and their day of the chart.
        var data = new
        {
            rows = matches.Select(m => new[]
            {
                m.ChestsOpened,
                m.TeamChestsOpened,
                m.TreasureFinds.Count,
                m.TeamTreasureFinds.Count,
                IsThisSession(m) ? 1 : 0,
                dayIndex.TryGetValue(When(m).Date, out var d) ? d : -1,
            }).ToList(),
            days = days.Select(d => d.ToString(L.S("report.d_mmm"), Fr)).ToList(),
            locale = L.Culture.Name,
            lang = L.Code,
            manual = manualAdjust,
            text = new
            {
                // " : " is what the chart tooltips use between the day and the count.
                sep = L.S("report.text"),
                chest = L.S("report.chest"),
                chests = L.S("report.chests_2"),
                bestDay = L.S("report.best_day"),
                hero = L.S("report.chests_in_these_matches"),
                heroSub = L.S("report.opened_or_destroyed_by_you_0"),
                manualOff = L.S("report.0_of_them_added_by_hand"),
                squad = L.S("report.you_0_by_your_teammates"),
                every = L.S("report.1_every_0_chests"),
                teamTreasures = L.S("report.0_by_the_team_estimate"),
            },
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data);
        sb.Append($"""<script type="application/json" id="cfdata">{json}</script>""");
        return sb.ToString();
    }

    /// <summary>Messages of content.json for these days (text only, escaped).</summary>
    private static string NoticeCards() => string.Concat(TreasureCatalog.ActiveNotices(DateTime.UtcNow)
        .Select(n => $"<div class=\"notice{(n.Level == "warning" ? " warning" : "")}\">{(n.TitleIn(L.Code) is { Length: > 0 } title ? $"<b>{H(title)}</b><br>" : "")}{H(n.TextIn(L.Code))}{(n.Link != null ? $"<br><a href=\"{H(n.Link)}\" target=\"_blank\" rel=\"noopener\">{L.S("report.more_info")}</a>" : "")}</div>"));

    private static string LoadingCard(ScanProgress? p)
    {
        if (p == null)
        {
            return "";
        }
        var pct = p.Total > 0 ? (int)Math.Round(100.0 * p.Done / p.Total) : 0;
        return L.F("report.div_class_loading_div_class_spin", p.Done, p.Total, pct);
    }

    private static string ProfilesLine(IReadOnlyList<Profile> profiles, string player)
    {
        var others = profiles.Where(p => p.Name != player).Select(p => H(p.Name)).ToList();
        if (others.Count == 0)
        {
            return "";
        }
        return $"""<div class="profiles muted">{L.S("report.other_profiles_on_this_pc")}{string.Join(", ", others)} · {L.S("report.switch_profile_in_the_counter")}</div>""";
    }

    /// <summary>Style of the OBS page: the one chosen for the overlay ("hud" or "classic").</summary>
    public static volatile string OverlayStyle = "hud";

    /// <summary>What the overlay shows right now (also written by <see cref="WriteAll"/>, so that the OBS page never goes back).</summary>
    private static volatile OverlayView? LastOverlay;

    /// <summary>Rewrites only the OBS overlay page (called on every live update).</summary>
    public static void WriteOverlay(Store store, OverlayView view)
    {
        LastOverlay = view;
        try
        {
            WriteAtomic(store.OverlayPath, Overlay(view));
        }
        catch
        {
            // the page is a convenience: never stop the tracker for it
        }
    }

    public static string Overlay(OverlayView v) => OverlayStyle == "classic" ? OverlayClassic(v) : OverlayHud(v);

    /// <summary>
    /// The HUD overlay as a web page, for OBS ("Browser" source, local file): transparent, figures outlined like the
    /// game's, same rows as the overlay on screen. Refreshes itself every 5 seconds.
    /// </summary>
    private static string OverlayHud(OverlayView v)
    {
        // The last finished match stays during the next one; the red dot next to the total says a match is in progress.
        var state = Row(L.S("report.last"), v.Last ?? "—", "");
        var squad = v.Squad != null ? Row(OverlayModel.SquadLabel, v.Squad, "") : "";
        static string Row(string label, string value, string cls) =>
            $"<div class=\"r {cls}\"><span>{H(label)}</span>{(value.Length > 0 ? $"<span class=\"sep\">•</span><b>{H(value)}</b>" : "")}</div>";
        return $$"""
            <!doctype html><html lang="{{L.Code}}"><head><meta charset="utf-8"><meta http-equiv="refresh" content="5">
            <title>{{L.S("report.chest_overlay")}}</title>
            <style>
            html,body{margin:0;background:transparent}
            body{padding:10px 14px;display:inline-block;color:#fff;font-family:Bahnschrift,"Segoe UI",sans-serif;font-style:italic;font-weight:600;text-align:right;
                 -webkit-text-stroke:4px #0b0f18;paint-order:stroke fill;letter-spacing:.01em}
            .total{display:flex;align-items:center;justify-content:flex-end;gap:10px;font-size:46px;font-weight:700;font-stretch:condensed;line-height:1.05}
            .total.live{color:#ffd23f}
            .total svg{width:30px;height:26px;flex:none}
            .r{display:flex;align-items:center;justify-content:flex-end;gap:8px;font-size:21px;font-stretch:semi-condensed;line-height:1.3}
            .r.gold b{color:#ffd23f}
            .sep{opacity:.9}
            .dot{width:13px;height:13px;border-radius:50%;background:#ff3b30;box-shadow:0 0 0 2px #0b0f18;flex:none}
            .t{color:#d6beff}.t .star{color:#c49bff}
            </style></head><body>
            <div class="total{{(v.CurrentLive && v.Current is { } c && c != "…" ? " live" : "")}}">{{(v.CurrentLive ? "<i class=\"dot\"></i>" : "")}}<svg viewBox="0 0 30 26" aria-hidden="true"><rect x="2" y="10" width="26" height="14" rx="2" fill="#ffd23f" stroke="#0b0f18" stroke-width="2.5"/><path d="M2 12 Q15 -2 28 12" fill="#e0a526" stroke="#0b0f18" stroke-width="2.5"/><rect x="12.5" y="12" width="5" height="6" rx="1" fill="#0b0f18"/></svg>{{H(v.Total)}}</div>
            {{state}}
            {{Row(L.S("report.session"), v.Session, "")}}
            {{squad}}
            <div class="r t"><span class="star">★</span><b>{{H(v.Treasures)}}</b></div>
            </body></html>
            """;
    }

    /// <summary>The classic overlay (dark card) as a web page, for OBS.</summary>
    private static string OverlayClassic(OverlayView v)
    {
        var rows = new StringBuilder();
        foreach (var r in v.Rows)
        {
            rows.Append($"<div class=\"row{(r.Treasure ? " t" : "")}\"><span>{H(r.Label)}</span><b>{H(r.Value)}{(r.Detail != null ? $" <small>{H(r.Detail)}</small>" : "")}</b></div>");
        }
        return $$"""
            <!doctype html><html lang="{{L.Code}}"><head><meta charset="utf-8"><meta http-equiv="refresh" content="5">
            <title>{{L.S("report.chest_overlay")}}</title>
            <style>
            html,body{margin:0;background:transparent;color:#e2e2e8;font:500 16px/1.3 "Segoe UI","Yu Gothic UI","Meiryo",system-ui,sans-serif}
            .box{display:inline-block;min-width:260px;padding:14px 18px 12px;border-radius:16px;background:rgba(18,18,22,.86);border:1px solid #3a3a42;text-shadow:0 1px 3px rgba(0,0,0,.6)}
            .head{display:flex;justify-content:space-between;gap:16px;font:700 12px "Segoe UI","Yu Gothic UI","Meiryo",sans-serif;letter-spacing:.08em;color:#9696a2}
            .live{color:#60d680}
            .counters{display:flex;align-items:stretch;gap:18px;margin:4px 0 10px}
            .counters>div{display:flex;flex-direction:column}
            .sep{width:1px;background:#2c2c34;margin:8px 0 2px}
            .big{font-size:40px;font-weight:800;line-height:1.1;font-variant-numeric:tabular-nums}
            .total{color:#f2b84b}.cur{color:#6ee096}.none{color:#50505c}
            .cap{font-size:11px;font-weight:600;color:#82828e}
            .rows{border-top:1px solid #2c2c34;padding-top:8px;display:grid;grid-template-columns:auto 1fr;gap:4px 12px}
            .row{display:contents}.row span{font-size:13px;font-weight:600;color:#82828e}.row b{font-weight:500}
            .row.t b{color:#c4a0ff}.row small{font-size:11px;font-weight:600;color:#82828e}
            </style></head><body><div class="box">
            <div class="head"><span>{{L.S("report.chests")}}</span>{{(v.Badge != null ? $"<span class=\"live\">{H(v.Badge)}</span>" : "")}}</div>
            <div class="counters">
              <div><span class="big total">{{H(v.Total)}}</span><span class="cap">{{L.S("report.total")}}</span></div>
              <div class="sep"></div>
              <div><span class="big {{(v.Current == null ? "none" : v.CurrentLive ? "cur" : "")}}">{{H(v.Current ?? "—")}}</span><span class="cap">{{H(v.CurrentCaption)}}</span></div>
            </div>
            <div class="rows">{{rows}}</div>
            </div></body></html>
            """;
    }

    public static string Csv(TrackerData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine(L.S("report.date_mode_player_placement_players_chests"));

        foreach (var m in Profiles.Counted(data).OrderBy(When))
        {
            var t = string.Join(" + ", m.TreasureFinds.Select(f => f.DisplayName));
            sb.AppendLine(string.Join(";",
                When(m).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                Pretty.Playlist(m.Playlist), m.PlayerName, m.Placement, m.TotalPlayers,
                m.ChestsOpened, m.TeamChestsOpened, m.AmmoBoxesOpened, t, m.ReplayFile));
        }
        return sb.ToString();
    }
}
