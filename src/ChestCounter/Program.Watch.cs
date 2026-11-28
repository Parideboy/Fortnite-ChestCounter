using ChestCounter;

/// <summary>Following the replays folder and Fortnite: file changes, hints, closing with the game.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    static void ToggleStartWithFortnite()
    {
        var on = !config.StartWithFortnite;
        if (OperatingSystem.IsWindows() && FortniteWatch.Apply(on, dataDir))
        {
            config.StartWithFortnite = on;
            return;
        }
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(L.T("Ouvrir avec Fortnite : impossible ici, lance le compteur depuis ChestCounter.exe.",
            "Open with Fortnite: not possible here, run the counter from ChestCounter.exe.",
            "Abrir con Fortnite: no es posible aquí, abre el contador desde ChestCounter.exe."));
        Console.ResetColor();
    }

    static void AnnounceNewProfiles()
    {
        if (!tracker.NewProfilesFound)
        {
            return;
        }
        tracker.NewProfilesFound = false;
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine(L.T("Plusieurs comptes Fortnite ont enregistré des replays sur ce PC : chacun a son profil. Choisis le tien en haut de la fenêtre, à côté du nom.",
            "Several Fortnite accounts recorded replays on this PC: each one has its own profile. Choose yours at the top of the window, next to the name.",
            "Varias cuentas de Fortnite grabaron repeticiones en este PC: cada una tiene su perfil. Elige la tuya arriba de la ventana, junto al nombre."));
        Console.ResetColor();
    }

    // Replays folder: Windows tells us when a file changes, instead of us re-reading the folder all the time.
    static void WatchReplays()
    {
        watcher?.Dispose();
        watcher = null;
        try
        {
            if (Directory.Exists(config.DemosFolder))
            {
                var w = new FileSystemWatcher(config.DemosFolder, "*.replay")
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                    EnableRaisingEvents = true,
                };
                w.Created += (_, _) => { watcherFired = true; wake.Set(); };
                w.Changed += (_, _) => { watcherFired = true; wake.Set(); };
                w.Renamed += (_, _) => { watcherFired = true; wake.Set(); };
                watcher = w;
            }
        }
        catch
        {
            watcher = null; // fall back to the periodic scan
        }
    }

    // Fortnite has been running a long time and not a single replay was written since the counter started: replays are
    // most likely off in Fortnite (the setting cannot be read from outside the game). Said once per session.
    static void CheckReplaysRecorded()
    {
        if (replaysHintShown || !OperatingSystem.IsWindows())
        {
            return;
        }
        if (!FortniteWatch.IsFortniteRunning())
        {
            return;
        }
        fortniteSeenAt ??= DateTime.UtcNow;
        if (DateTime.UtcNow - fortniteSeenAt < TimeSpan.FromMinutes(40))
        {
            return;
        }
        var recent = tracker.ReplayFiles().Any(f => f.LastWriteTimeUtc >= startedAt);
        if (recent)
        {
            replaysHintShown = true; // replays are recorded: nothing to say
            return;
        }
        replaysHintShown = true;
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(L.T("Fortnite est ouvert depuis 40 minutes et aucun replay n'a été enregistré. Si tu as joué des parties, vérifie dans Fortnite  Paramètres → Jeu → Rediffusions → Enregistrer les rediffusions.",
            "Fortnite has been open for 40 minutes and no replay was recorded. If you played matches, check in Fortnite  Settings → Game → Replays → Record Replays.",
            "Fortnite lleva 40 minutos abierto y no se ha grabado ninguna repetición. Si has jugado partidas, comprueba en Fortnite  Ajustes → Juego → Repeticiones → Grabar repeticiones."));
        Console.ResetColor();
    }

    static void CheckAutoClose()
    {
        var now = DateTime.UtcNow;
        if (FortniteWatch.IsFortniteRunning())
        {
            fortniteClosedSince = null;
            autoCloseAt = null; // Fortnite started again
            return;
        }
        fortniteClosedSince ??= now;
        // Wait for the last match to be counted (at most 5 minutes, in case a replay was left unfinished by a crash).
        var lastMatchDone = !tracker.IsLive && !tracker.HasPending && !tracker.IsFinishing;
        if (!lastMatchDone && now - fortniteClosedSince < TimeSpan.FromMinutes(5))
        {
            return;
        }
        if (autoCloseAt == null)
        {
            autoCloseAt = now.AddSeconds(30);
        }
        else if (now >= autoCloseAt)
        {
            quit = true;
        }
    }
}
