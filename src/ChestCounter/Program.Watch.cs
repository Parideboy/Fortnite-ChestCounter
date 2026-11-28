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
        Console.WriteLine(L.S("program.open_with_fortnite_not_possible_here"));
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
        Console.WriteLine(L.S("program.several_fortnite_accounts_recorded_replays_on"));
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
        Console.WriteLine(L.S("program.fortnite_has_been_open_for_40"));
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
