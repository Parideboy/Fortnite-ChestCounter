using ChestCounter;

/// <summary>The state of the counter, sent to the page of the graphical interface at each refresh.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    static object GuiState()
    {
        try
        {
            var state = BuildGuiState();
            lastGuiState = state;
            return state;
        }
        catch
        {
            return lastGuiState ?? new { }; // the history was being written at that very moment: the previous state
        }
    }

    static object BuildGuiState()
    {
        var view = Profiles.View(data, config);
        var matches = view.Matches;
        var profile = Profiles.Current(data, config);
        string kind, text;
        if (autoCloseAt is { } closeAt)
        {
            kind = "busy";
            text = L.T($"Fortnite est fermé : le compteur se ferme dans {Math.Max(0, (int)Math.Ceiling((closeAt - DateTime.UtcNow).TotalSeconds))} s", $"Fortnite is closed: the counter closes in {Math.Max(0, (int)Math.Ceiling((closeAt - DateTime.UtcNow).TotalSeconds))} s", $"Fortnite está cerrado: el contador se cierra en {Math.Max(0, (int)Math.Ceiling((closeAt - DateTime.UtcNow).TotalSeconds))} s");
        }
        else if (tracker.IsLive)
        {
            kind = "live";
            text = tracker.LiveMatch is { } live
                ? L.T($"Partie en cours : {L.Count(live.ChestsOpened, "coffre", "chest", "cofre")}", $"Match in progress: {L.Count(live.ChestsOpened, "coffre", "chest", "cofre")}", $"Partida en curso: {L.Count(live.ChestsOpened, "coffre", "chest", "cofre")}")
                : L.T("Partie en cours", "Match in progress", "Partida en curso", "試合中");
        }
        else if (tracker.IsFinishing || tracker.HasPending || ReportWriter.Progress != null)
        {
            kind = "busy";
            text = L.T("Comptage des coffres…", "Counting the chests…", "Contando los cofres…");
        }
        else if (!Directory.Exists(config.DemosFolder))
        {
            kind = "warn";
            text = L.T("Dossier des replays introuvable", "Replays folder not found", "Carpeta de repeticiones no encontrada");
        }
        else
        {
            kind = "";
            text = L.T("En attente d'une partie", "Waiting for a match", "Esperando una partida");
        }

        var last = matches.OrderByDescending(m => m.MatchStartUtc ?? m.AnalyzedAtUtc).FirstOrDefault();
        var session = matches.Where(ReportWriter.IsThisSession).ToList();
        var u = Volatile.Read(ref update);
        static string ColorClass(ConsoleColor c) => c switch
        {
            ConsoleColor.Red or ConsoleColor.DarkRed => "err",
            ConsoleColor.Yellow or ConsoleColor.DarkYellow => "warn",
            ConsoleColor.Green or ConsoleColor.DarkGreen => "ok",
            ConsoleColor.Cyan or ConsoleColor.DarkCyan => "info",
            ConsoleColor.Magenta or ConsoleColor.DarkMagenta => "tre",
            ConsoleColor.DarkGray => "mut",
            _ => "",
        };
        var progress = ReportWriter.Progress;
        return new
        {
            txt = GuiPage.Texts(),
            lang = L.Code,
            appName,
            version = AppInfo.VersionText,
            player = profile?.Name,
            firstRun = welcome,
            autoClose = autoCloseAt != null,
            status = new { kind, text },
            total = L.N(view.TotalChests),
            manual = view.ManualAdjust,
            manualText = (view.ManualAdjust > 0 ? "+" : "") + L.N(view.ManualAdjust),
            // "Opened this week" is offered while a treasure week is running (its number).
            manualWeek = TreasureCatalog.WeekOf(DateTime.UtcNow)?.Number,
            // The pencil's history (issue #27): newest first, the "earlier" entry last.
            manualHistory = Profiles.ManualHistory(data, config).Select(e => new
            {
                id = e.Id,
                chests = (e.Chests > 0 ? "+" : "") + L.N(e.Chests),
                what = e.Kind switch
                {
                    ManualEntry.Estimate => L.T($"estimation · {L.N(e.CareerMatches ?? 0)} parties", $"estimate · {L.N(e.CareerMatches ?? 0)} matches", $"estimación · {L.N(e.CareerMatches ?? 0)} partidas"),
                    ManualEntry.Earlier => L.T("ajouts précédents", "earlier additions", "añadidos anteriores"),
                    _ => TreasureCatalog.Weeks.FirstOrDefault(w => w.From == e.WeekFromUtc) is { } wk
                        ? L.T($"semaine {wk.Number}", $"week {wk.Number}", $"semana {wk.Number}")
                        : "",
                },
                when = e.AddedUtc is { } added ? L.DateTimeShort(L.Shown(added)) : "",
            }).ToList(),
            session = L.N(session.Sum(m => m.ChestsOpened)),
            sessionMatches = L.N(session.Count),
            last = last == null ? null : new { chests = L.N(last.ChestsOpened), when = L.DateTimeShort(L.Shown(last.MatchStartUtc ?? last.AnalyzedAtUtc)), mode = Pretty.Playlist(last.Playlist) },
            squad = config.ShowSquadTotal && view.TeamChests > 0 ? new { total = L.N(view.SquadChests), team = L.N(view.TeamChests) } : null,
            treasures = L.N(matches.Sum(m => m.TreasureFinds.Count)),
            matches = L.N(matches.Count),
            average = matches.Count > 0 ? ((double)view.CountedChests / matches.Count).ToString("F1", L.Culture) : "0",
            progress = progress == null ? null : new { done = progress.Done, total = progress.Total },
            update = u == null ? null : new { version = u.Version.ToString(3), notes = u.WhatsNew, url = u.PageUrl },
            // First launch after an update: what this version brings (the notes are built into the exe).
            whatsNew = showWhatsNew && u == null ? ReleaseNotes.WhatsNew(ReleaseNotes.Embedded, L.Code) : null,
            updatesOn = config.UpdateMode != "off",
            activity = log.Last(60).Select(line => line.Select(s => new { t = s.Text, c = ColorClass(s.Fg) })).ToList(),
            overlay = new
            {
                show = config.ShowOverlay,
                running = OperatingSystem.IsWindows() && NativeOverlay.IsRunning,
                visible = OperatingSystem.IsWindows() && NativeOverlay.IsVisible,
                locked = OperatingSystem.IsWindows() && NativeOverlay.IsLocked,
                style = config.OverlayStyle,
                size = config.OverlaySize,
                opacity = config.OverlayOpacity,
                sizes = OverlayAppearance.Sizes,
                opacities = OverlayAppearance.Opacities,
                squad = config.ShowSquadTotal,
            },
            profiles = Profiles.List(data).Select(p => new { key = p.Key, name = p.Name, matches = L.N(p.Matches), chests = L.N(p.Chests) }).ToList(),
            profileKey = profile?.Key,
            settings = new
            {
                language = L.Code,
                languages = L.Codes.Select(c => new[] { c, L.NativeName(c) }).ToList(),
                windowed = guiWindowed,
                minimizeToTray = config.MinimizeToTray,
                startWithFortnite = config.StartWithFortnite,
                canStartWithFortnite = OperatingSystem.IsWindows() && AppInfo.ExePath != null,
                updateMode = config.UpdateMode,
                timeZone = config.TimeZone,
                clockFormat = config.ClockFormat,
                localZone = L.LocalOffset,
                windowsClock = L.WindowsClock24 ? "24" : "12",
                demos = config.DemosFolder,
                demosExists = Directory.Exists(config.DemosFolder),
                autoCleanupReplays = config.AutoCleanupReplays,
                replaysToKeep = Math.Max(10, config.ReplaysToKeep),
                protectedPaths = config.ProtectedReplayPaths.ToList(),
            },
            paths = new { data = store.Folder, overlay = Path.GetFullPath(store.OverlayPath), errorLog = File.Exists(store.ErrorLogPath) ? store.ErrorLogPath : null },
            canUninstall = OperatingSystem.IsWindows() && AppInfo.ExePath != null,
            notices = TreasureCatalog.ActiveNotices(DateTime.UtcNow).Where(n => !config.DismissedNotices.Contains(n.Id))
                .Select(n => new { id = n.Id, level = n.Level, title = n.TitleIn(L.Code), text = n.TextIn(L.Code), link = n.Link }).ToList(),
            reportStamp = File.Exists(store.ReportPath) ? File.GetLastWriteTimeUtc(store.ReportPath).Ticks.ToString() : "",
        };
    }
}
