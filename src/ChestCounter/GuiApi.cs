using System.Diagnostics;
using ChestCounter;

/// <summary>The actions of the page of the graphical interface (a name and a value), run on the main loop.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    // Runs on the main loop (the counter's state is only changed there), the page waits for the result.
    static object? GuiAction(string name, System.Text.Json.JsonElement value)
    {
        var done = new TaskCompletionSource<object?>();
        guiActions.Enqueue(() =>
        {
            try { done.SetResult(RunGuiAction(name, value)); }
            catch (Exception ex) { done.SetResult(new { error = ex.Message }); }
        });
        wake.Set();
        return done.Task.Wait(TimeSpan.FromSeconds(20)) ? done.Task.Result : null;
    }

    static object? RunGuiAction(string name, System.Text.Json.JsonElement value)
    {
        bool Bool() => value.ValueKind == System.Text.Json.JsonValueKind.True;
        string Str() => value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() ?? "" : value.ToString();
        int Int() => value.ValueKind == System.Text.Json.JsonValueKind.Number ? value.GetInt32() : ChestEstimate.ParseNumber(Str()) ?? 0;
        var settingsChanged = true;
        object? result = null;
        switch (name)
        {
            case "dismissWelcome": welcome = false; settingsChanged = false; break;
            case "dismissNotice":
                // only an information can be closed: a warning stays until its end date
                if (TreasureCatalog.Notices.FirstOrDefault(n => n.Id == Str()) is { Level: "info" } closed && !config.DismissedNotices.Contains(closed.Id))
                {
                    config.DismissedNotices.Add(closed.Id);
                    store.SaveConfig(config);
                }
                settingsChanged = false;
                break;
            case "keepOpen":
                // Opened with Fortnite, closing after it: the player wants it to stay open.
                autoCloseAt = null;
                auto = false;
                settingsChanged = false;
                break;
            case "dismissWhatsNew":
                showWhatsNew = false;
                config.LastVersion = AppInfo.VersionText;
                break;
            case "toggleOverlayVisible": if (OperatingSystem.IsWindows()) NativeOverlay.Toggle(); settingsChanged = false; break;
            case "toggleOverlayLock": if (OperatingSystem.IsWindows()) NativeOverlay.ToggleLock(); settingsChanged = false; break;
            case "checkUpdate": CheckForUpdate(); settingsChanged = false; break;
            case "installUpdate": if (Volatile.Read(ref update) is { } u) InstallUpdate(u); settingsChanged = false; break;
            case "showOverlay": if (Bool() != config.ShowOverlay) ToggleOverlay(); break;
            case "overlayStyle":
                if (Array.IndexOf(NativeOverlay.Styles, Str()) >= 0)
                {
                    config.OverlayStyle = Str();
                    if (OperatingSystem.IsWindows()) NativeOverlay.SetStyle(config.OverlayStyle);
                }
                break;
            case "overlaySize": config.OverlaySize = OverlayAppearance.ClampSize(Int()); ApplyOverlayAppearance(); break;
            case "overlayOpacity": config.OverlayOpacity = OverlayAppearance.ClampOpacity(Int()); ApplyOverlayAppearance(); break;
            case "showSquadTotal": config.ShowSquadTotal = Bool(); break;
            case "showSquadInReport": config.ShowSquadInReport = Bool(); store.SaveConfig(config); settingsChanged = false; break;
            case "showTeamInReport": config.ShowTeamTreasuresInReport = Bool(); store.SaveConfig(config); settingsChanged = false; break;
            case "language":
                if (L.Normalize(Str()) is { } code)
                {
                    config.Language = code;
                    L.Set(code);
                    appName = L.T("Compteur de coffres Fortnite", "Fortnite Chest Counter", "Contador de cofres de Fortnite", "Fortnite 宝箱カウンター");
                }
                break;
            case "profile": if (Profiles.List(data).Any(p => p.Key == Str())) config.Profile = Str(); break;
            case "minimizeToTray":
                config.MinimizeToTray = Bool();
                if (OperatingSystem.IsWindows()) GuiWindow.MinimizeToTray = config.MinimizeToTray;
                break;
            case "startWithFortnite": if (Bool() != config.StartWithFortnite) ToggleStartWithFortnite(); break;
            case "autoCleanupReplays": config.AutoCleanupReplays = Bool(); break;
            case "replaysToKeep": if (Int() >= 10) config.ReplaysToKeep = Int(); break;
            // The manual review: the list is computed on request (it hashes every replay), never at each refresh.
            case "cleanupReview": result = CleanupReview(); settingsChanged = false; break;
            case "cleanupDelete":
                // Only a file name, checked again against the list the cleanup would choose right now.
                result = new { freed = ReplayCleanup.DeleteByName(config, store.LoadData(), Str(), DateTime.UtcNow) };
                settingsChanged = false;
                break;
            case "protectReplayPath":
                if (ReplayCleanup.NormalizeProtectedPath(Str()) is not { } protectedPath)
                {
                    result = new { error = GuiPage.Texts()["protectedInvalid"] };
                    settingsChanged = false;
                }
                else if (!ReplayCleanup.Covered(protectedPath, config.ProtectedReplayPaths))
                {
                    config.ProtectedReplayPaths.Add(protectedPath);
                }
                break;
            case "unprotectReplayPath":
                config.ProtectedReplayPaths.RemoveAll(p => string.Equals(p, Str(), StringComparison.OrdinalIgnoreCase));
                break;
            case "updateMode": config.UpdateMode = Str() is "auto" or "off" ? Str() : "prompt"; break;
            case "timeZone": config.TimeZone = Str(); config.ApplyTimeSettings(); break;
            case "clockFormat": config.ClockFormat = Str(); config.ApplyTimeSettings(); break;
            case "demosFolder":
                if (Str().Trim().Trim('"') is { Length: > 0 } folder && folder != config.DemosFolder)
                {
                    config.DemosFolder = folder;
                    WatchReplays();
                    nextScan = DateTime.UtcNow;
                }
                break;
            case "manualChests":
            {
                var view = Profiles.View(data, config);
                Profiles.SetManual(data, config, Math.Clamp(Int(), -view.CountedChests, 10_000_000));
                store.SaveData(data);
                break;
            }
            case "manualAdd":
            case "manualEstimate":
            {
                // Added to what was already added. The total never goes below 0 chests nor above 10 million.
                var view = Profiles.View(data, config);
                int chests, career = 0;
                var thisWeek = false;
                var isObject = value.ValueKind == System.Text.Json.JsonValueKind.Object;
                if (isObject)
                {
                    chests = value.TryGetProperty("chests", out var c) && c.TryGetInt32(out var ci) ? ci : 0;
                    career = value.TryGetProperty("career", out var k) && k.TryGetInt32(out var ki) ? ki : 0;
                    thisWeek = value.TryGetProperty("thisWeek", out var tw) && tw.ValueKind == System.Text.Json.JsonValueKind.True;
                }
                else
                {
                    chests = Int();
                }
                // An estimate replaces the previous one: its chests are not in the room left.
                var previousEstimate = name == "manualEstimate" ? Profiles.ManualHistory(data, config).Where(e => e.Kind == ManualEntry.Estimate).Sum(e => e.Chests) : 0;
                var current = view.ManualAdjust - previousEstimate;
                chests = Math.Clamp(chests, -view.CountedChests - current, 10_000_000 - current);
                if (chests != 0 || previousEstimate != 0)
                {
                    var week = thisWeek && name == "manualAdd" ? TreasureCatalog.WeekOf(DateTime.UtcNow)?.From : null;
                    Profiles.AddManual(data, config, chests, name == "manualEstimate" ? career : null, week);
                    store.SaveData(data);
                }
                break;
            }
            case "manualRemove":
                if (Profiles.RemoveManual(data, config, Str()))
                {
                    store.SaveData(data);
                }
                break;
            case "estimate":
            {
                var view = Profiles.View(data, config);
                settingsChanged = false;
                if (view.Matches.Count < ChestEstimate.MinCountedMatches)
                {
                    result = new { error = string.Format(GuiPage.Texts()["estimateTooFew"].Replace("{0}", "{0}"), ChestEstimate.MinCountedMatches) };
                }
                else if (ChestEstimate.FromCareer(view, Int()) is { } e)
                {
                    var avg = e.Average.ToString("0.0", L.Culture);
                    result = new
                    {
                        chests = e.Chests,
                        career = e.CareerMatches,
                        chestsText = L.N(e.Chests),
                        text = L.T($"({L.N(e.CareerMatches)} − {L.N(e.CountedMatches)} déjà comptées) × {avg} coffres en moyenne = {L.N(e.Chests)} coffres (remplace l'estimation précédente)",
                            $"({L.N(e.CareerMatches)} − {L.N(e.CountedMatches)} already counted) × {avg} chests on average = {L.N(e.Chests)} chests (replaces the previous estimate)",
                            $"({L.N(e.CareerMatches)} − {L.N(e.CountedMatches)} ya contadas) × {avg} cofres de media = {L.N(e.Chests)} cofres (sustituye la estimación anterior)"),
                    };
                }
                else
                {
                    result = new { error = GuiPage.Texts()["estimateNothing"] };
                }
                break;
            }
            case "obtained":
                if (value.ValueKind == System.Text.Json.JsonValueKind.Object && value.TryGetProperty("id", out var prizeId)
                    && TreasureCatalog.Weeks.SelectMany(w => w.Prizes).Prepend(TreasureCatalog.PirateShopAccess).Any(p => p.Id == prizeId.GetString()))
                {
                    Profiles.SetObtained(data, config, prizeId.GetString()!, value.TryGetProperty("on", out var on) && on.ValueKind == System.Text.Json.JsonValueKind.True);
                    store.SaveData(data);
                    ReportWriter.WriteAll(store, config, data);
                }
                settingsChanged = false;
                break;
            case "copyObsPath": CopyToClipboard(Path.GetFullPath(store.OverlayPath)); settingsChanged = false; break;
            case "openDataFolder": Open(store.Folder); settingsChanged = false; break;
            case "openErrorLog": if (File.Exists(store.ErrorLogPath)) Open(store.ErrorLogPath); settingsChanged = false; break;
            case "openIssues": Open(AppInfo.IssuesUrl); settingsChanged = false; break;
            case "openRepo": Open(AppInfo.RepoUrl); settingsChanged = false; break;
            case "uninstall": result = UninstallNow(Bool()); settingsChanged = false; break;
            case "quit": quit = true; settingsChanged = false; break;
            default: settingsChanged = false; break;
        }
        if (settingsChanged)
        {
            store.SaveConfig(config);
            ReportWriter.WriteAll(store, config, data);
            UpdateOverlay(store, config, data, tracker.LiveMatch, tracker.IsLive);
        }
        return result;
    }

    static object CleanupReview()
    {
        try
        {
            var candidates = ReplayCleanup.Candidates(config, store.LoadData(), DateTime.UtcNow);
            return new
            {
                files = candidates.Select(f => new
                {
                    name = f.Name,
                    size = $"{f.Length / 1048576.0:0.0} MiB",
                    when = L.DateTimeShort(L.Shown(f.LastWriteTimeUtc)),
                }).ToList(),
                total = string.Format(GuiPage.Texts()["reviewTotal"], L.N(candidates.Count), $"{candidates.Sum(f => f.Length) / 1048576.0:0.0} MiB"),
            };
        }
        catch (Exception ex) { return new { error = ex.Message }; }
    }

    static void Open(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            Console.WriteLine(L.T($"Ouvre ce fichier dans ton navigateur : {path}", $"Open this file in your browser: {path}", $"Abre este archivo en tu navegador: {path}"));
        }
    }
}
