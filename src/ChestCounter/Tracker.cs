using System.Text;

namespace ChestCounter;

/// <summary>
/// Watches the Fortnite Demos folder, analyzes every finished replay once and accumulates the results.
/// </summary>
public sealed class Tracker
{
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(10);

    /// <summary>Replay finalized by Fortnite (no longer live, real key written): only a few quiet seconds are needed.</summary>
    private static readonly TimeSpan FinalizedQuietPeriod = TimeSpan.FromSeconds(4);

    /// <summary>A finished replay not modified for this long is complete for sure (replays left from earlier).</summary>
    private static readonly TimeSpan OldReplayAge = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Fortnite appends to the replay of a match in progress about every 25 s. Still flagged "live" but untouched for
    /// this long: the recording was cut (Fortnite crashed or was killed) and will never be finished.
    /// </summary>
    private static readonly TimeSpan AbandonedLiveAge = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ParseTimeout = TimeSpan.FromMinutes(3);

    private readonly Store _store;
    private readonly Config _config;
    private readonly TrackerData _data;
    private readonly Dictionary<string, long> _lastSeenSize = new();
    private DateTime _nextCleanupUtc;

    public Tracker(Store store, Config config, TrackerData data)
    {
        _store = store;
        _config = config;
        _data = data;

        // Matches of other modes saved by older versions (OG, Reload, LTM...): no longer counted (kept in the file).
        // Before version 1.1, matches of other accounts were rejected ("autre joueur"): they now get their own profile.
        foreach (var key in _data.ProcessedFiles.Where(kv => kv.Value.StartsWith("autre joueur", StringComparison.Ordinal)).Select(kv => kv.Key).ToList())
        {
            _data.ProcessedFiles.Remove(key);
        }
    }

    public TrackerData Data => _data;

    /// <summary>True while a replay is waiting to be finished / to become stable.</summary>
    public bool HasPending { get; private set; }

    /// <summary>True when a match has just ended and its replay is about to be read: check again within seconds.</summary>
    public bool IsFinishing { get; private set; }

    /// <summary>Gives the memory used by the analysis back to Windows (the tool idles at a few MB).</summary>
    private static void ReleaseMemory()
    {
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
    }

    /// <summary>Called after each replay of a scan (the window's actions are run there during a long batch).</summary>
    public Action? BetweenFiles { get; set; }

    /// <summary>True when the counter is quitting: a scan stops after the replay being read.</summary>
    public Func<bool>? StopRequested { get; set; }

    public static string FileKey(FileInfo f) => $"{f.Name}|{f.Length}|{f.LastWriteTimeUtc.Ticks}";

    public IEnumerable<FileInfo> ReplayFiles()
    {
        var dir = new DirectoryInfo(_config.DemosFolder);
        if (!dir.Exists)
        {
            return Enumerable.Empty<FileInfo>();
        }
        return dir.EnumerateFiles("*.replay", SearchOption.TopDirectoryOnly).OrderBy(f => f.LastWriteTimeUtc);
    }

    public IEnumerable<FileInfo> UnprocessedFiles() => ReplayFiles().Where(f => !_data.ProcessedFiles.ContainsKey(FileKey(f)));

    /// <summary>Replays not analyzed yet and not being recorded (what the next scan will read).</summary>
    public int BacklogCount() => UnprocessedFiles().Count(f => ReplayHeaderProbe.IsLive(f.FullName) != true);

    public void MarkSkipped(IEnumerable<FileInfo> files)
    {
        foreach (var f in files)
        {
            _data.ProcessedFiles[FileKey(f)] = "skipped";
        }
        _store.SaveData(_data);
    }

    /// <summary>Result of the analysis of one replay.</summary>
    private sealed record Outcome(MatchRecord? Match = null, bool Updated = false, string? Skipped = null, string? Error = null);

    /// <summary>
    /// One pass over the folder. Returns the number of new matches recorded. Several replays at once (replays left
    /// from earlier) are shown as a progress bar and a summary; a single one (end of a match) gets its own line.
    /// </summary>
    /// <param name="ignoreQuietPeriod">Process finished replays immediately (used by --once).</param>
    public int Scan(bool ignoreQuietPeriod = false)
    {
        HasPending = false;
        IsFinishing = false;
        var ready = new List<FileInfo>();
        foreach (var file in UnprocessedFiles().ToList())
        {
            file.Refresh();
            if (!file.Exists)
            {
                continue;
            }
            if (!IsReady(file, ignoreQuietPeriod))
            {
                HasPending = true;
                continue;
            }
            ready.Add(file);
        }
        if (ready.Count == 0)
        {
            RunCleanup();
            return 0;
        }

        var batch = ready.Count >= 2;
        var profilesBefore = Profiles.List(_data).Count;
        var bar = batch ? new ProgressBar(L.S("tracker.analyzing_replays"), ready.Count) : null;
        var outcomes = new List<Outcome>();
        for (var i = 0; i < ready.Count; i++)
        {
            var file = ready[i];
            if (batch)
            {
                bar!.Update(i, file.Name);
                ReportWriter.Progress = new ScanProgress(i, ready.Count);
                ReportWriter.WriteAll(_store, _config, _data);
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                var mb = (file.Length / 1024 / 1024.0).ToString("F1", L.Culture);
                var justEnded = DateTime.UtcNow - file.LastWriteTimeUtc < TimeSpan.FromMinutes(2);
                Console.WriteLine(justEnded
                    ? L.F("tracker.match_over_analyzing_the_replay_mb", L.Stamp, mb)
                    : L.F("tracker.analyzing_mb", L.Stamp, file.Name, mb));
                Console.ResetColor();
            }

            var outcome = Process(file);
            outcomes.Add(outcome);
            if (_liveFile == file.FullName)
            {
                ClearLive(); // read (counted, skipped or unreadable): the match is over, whatever the outcome
            }
            if (!batch)
            {
                PrintOutcome(outcome);
            }
            // A long batch (first launch, new analysis version): the window stays usable between two replays,
            // and closing the counter stops it (the rest is analyzed at the next launch).
            BetweenFiles?.Invoke();
            if (StopRequested?.Invoke() == true)
            {
                break;
            }
        }

        if (batch)
        {
            bar!.Update(ready.Count);
            bar.Clear();
            ReportWriter.Progress = null;
            PrintBatchSummary(outcomes);
            if (profilesBefore < 2 && Profiles.List(_data).Count >= 2)
            {
                NewProfilesFound = true;
            }
        }

        var added = outcomes.Count(o => o.Match != null);
        if (added > 0 || batch)
        {
            ReportWriter.WriteAll(_store, _config, _data);
        }
        RunCleanup();
        return added;
    }

    private void RunCleanup()
    {
        if (!_config.AutoCleanupReplays || !OperatingSystem.IsWindows() || DateTime.UtcNow < _nextCleanupUtc) return;
        _nextCleanupUtc = DateTime.UtcNow.AddMinutes(1);
        try
        {
            var persisted = _store.LoadData();
            long bytes = 0;
            foreach (var file in ReplayCleanup.Candidates(_config, persisted, DateTime.UtcNow))
                bytes += ReplayCleanup.DeletePermanent(file, _config, persisted);
            if (bytes > 0)
                Console.WriteLine(L.F("tracker.cleanup_mib_freed", bytes / 1048576.0));
        }
        catch (Exception ex) { ErrorLog.Write("Replay cleanup failed", ex); }
    }

    /// <summary>Set when a scan found replays of a second account: the player should choose their profile.</summary>
    public bool NewProfilesFound { get; set; }

    private bool IsReady(FileInfo file, bool ignoreQuietPeriod)
    {
        var live = ReplayHeaderProbe.IsLive(file.FullName);
        var quietFor = DateTime.UtcNow - file.LastWriteTimeUtc;
        if (live == true)
        {
            // Match still being recorded, unless the recording was cut long ago (Process deals with it).
            return quietFor > AbandonedLiveAge;
        }

        // A completed flag can be written before the real key. Give it a minute to finalize;
        // afterwards Process records a clear missing-key outcome rather than attempting AES.
        if (live == false && ReplayHeaderProbe.KeyMissing(file.FullName))
        {
            IsFinishing = true;
            return quietFor > OldReplayAge;
        }

        if (live == false && (ignoreQuietPeriod || quietFor > OldReplayAge))
        {
            return true;
        }

        // The file must not have changed for a while and its size must be stable between two scans.
        var stable = _lastSeenSize.TryGetValue(file.FullName, out var size) && size == file.Length;
        _lastSeenSize[file.FullName] = file.Length;

        if (live == null)
        {
            // Header could not be read: be extra careful.
            return stable && quietFor > TimeSpan.FromMinutes(2);
        }

        // Fortnite clears the "live" flag and writes the real encryption key when it stops recording: the replay
        // is complete. Read it as soon as its size has not changed for a few seconds (two checks in a row).
        if (!ReplayHeaderProbe.KeyMissing(file.FullName))
        {
            IsFinishing = true;
            return stable && quietFor >= FinalizedQuietPeriod;
        }
        return stable && quietFor > QuietPeriod;
    }

    private Outcome Process(FileInfo file)
    {
        var key = FileKey(file);

        // Even a recording marked complete may still contain a zero-filled placeholder key.
        if (ReplayHeaderProbe.KeyMissing(file.FullName))
        {
            _data.ProcessedFiles[key] = "missing-key";
            _store.SaveData(_data);
            return new Outcome(Skipped: MissingKeyMessage());
        }

        MatchRecord record;
        string digest;
        try
        {
            record = Analyze(file, ParseTimeout, out digest);
        }
        catch (Exception ex)
        {
            // The key can change between the readiness probe and the snapshot read by Analyze.
            if (ex is Unreal.Core.Exceptions.InvalidReplayEncryptionKeyException)
            {
                HasPending = true;
                return new Outcome(Skipped: L.S("tracker.decryption_key_is_not_available_yet"));
            }
            var message = (ex as AggregateException)?.InnerException?.Message ?? ex.Message;
            ErrorLog.Write($"Unreadable replay: {file.FullName} ({file.Length} bytes, {file.LastWriteTime:yyyy-MM-dd HH:mm:ss})", ex);
            _data.ProcessedFiles[key] = "error: " + message;
            _store.SaveData(_data);
            return new Outcome(Error: $"{file.Name} : {message}");
        }

        record.ReplayFile = file.Name;

        if (GameModes.WhyNot(record) is { } notCounted)
        {
            // Only Battle Royale on the season's map counts (no OG, Reload, LTM, Creative...). Also drop a record left
            // by an older version of the tool for this replay.
            _data.Matches.RemoveAll(m => m.SessionId == record.SessionId);
            _data.ProcessedFiles[key] = "autre mode: " + (record.Playlist ?? "?");
            _store.SaveData(_data);
            return new Outcome(Skipped: L.F("tracker.not_counted", notCounted));
        }

        var existing = _data.Matches.FirstOrDefault(m => m.SessionId == record.SessionId);
        if (existing != null && existing.AnalyzerVersion >= record.AnalyzerVersion)
        {
            _data.ProcessedFiles[key] = record.SessionId;
            _store.SaveData(_data);
            return new Outcome(Skipped: L.S("tracker.match_already_counted_same_match_renamed"));
        }

        if (existing != null)
        {
            // Re-analysis with a newer version of the tool: replace the old record.
            record.AnalyzedAtUtc = existing.AnalyzedAtUtc;
            _data.Matches.Remove(existing);
        }

        _data.Matches.Add(record);
        file.Refresh();
        if (file.Exists && FileKey(file) == key)
            _data.ReplayEvidence[key] = new ReplayEvidence { SessionId = record.SessionId, Sha256 = digest };
        _data.ProcessedFiles[key] = record.SessionId;
        _store.SaveData(_data);

        // First match ever: its account becomes the profile.
        if (string.IsNullOrEmpty(_config.Profile))
        {
            _config.Profile = Profiles.Key(record);
            try { _store.SaveConfig(_config); } catch { /* ignore */ }
        }

        return new Outcome(record, Updated: existing != null);
    }

    private static string MissingKeyMessage() => L.S("tracker.decryption_key_is_missing_or_invalid");

    private void PrintOutcome(Outcome o)
    {
        if (o.Error != null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(L.F("tracker.cannot_read_this_replay", o.Error));
            Console.ResetColor();
            PrintErrorLogHint();
            return;
        }
        if (o.Skipped != null)
        {
            Console.WriteLine($"   {L.S("tracker.skipped")} : {o.Skipped}.");
            return;
        }

        var m = o.Match!;
        var current = Profiles.Current(_data, _config);
        // A match that has just ended on another account (several accounts on this PC, or a new one): that is the
        // account being played now, the counter follows it.
        var end = (m.MatchStartUtc ?? m.AnalyzedAtUtc).AddSeconds(m.DurationSeconds ?? 0);
        if (current != null && Profiles.Key(m) != current.Key && !o.Updated && DateTime.UtcNow - end < TimeSpan.FromMinutes(15))
        {
            _config.Profile = Profiles.Key(m);
            try { _store.SaveConfig(_config); } catch { /* ignore */ }
            PrintMatch(m, o.Updated);
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            var who = m.PlayerName ?? L.S("tracker.unknown_account");
            Console.WriteLine(L.F("tracker.match_played_on_the_account_the", who, current.Name));
            Console.ResetColor();
            return;
        }
        PrintMatch(m, o.Updated);
        if (current != null && Profiles.Key(m) != current.Key)
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            var name = m.PlayerName ?? L.S("tracker.unknown_account");
            Console.WriteLine(L.F("tracker.match_played_on_another_account_it", name, current.Name));
            Console.ResetColor();
        }
    }

    private void PrintErrorLogHint()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(L.F("tracker.details_in_usually_caused_by_a", _store.ErrorLogPath, AppInfo.IssuesUrl));
        Console.ResetColor();
    }

    private void PrintBatchSummary(List<Outcome> outcomes)
    {
        var matches = outcomes.Where(o => o.Match != null).Select(o => o.Match!).ToList();
        var skipped = outcomes.Count(o => o.Skipped != null);
        var errors = outcomes.Where(o => o.Error != null).Select(o => o.Error!).ToList();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write($"  ✔ {L.C(outcomes.Count, "tracker.replay_analyzed")}");
        Console.ResetColor();
        Console.Write(L.S("tracker.text"));
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"{L.C(matches.Count, "tracker.match")}, {L.C(matches.Sum(m => m.ChestsOpened), "tracker.chest_2")}");
        var treasures = matches.Sum(m => m.TreasureFinds.Count);
        if (treasures > 0)
        {
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.Write($", ★ {L.C(treasures, "tracker.treasure_2")}");
        }
        Console.ResetColor();
        Console.WriteLine();
        if (skipped > 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(L.F("tracker.skipped_modes_other_than_the_season", skipped));
            foreach (var reason in outcomes.Where(o => o.Skipped != null).Select(o => o.Skipped!).Distinct())
            {
                Console.WriteLine($"      {reason}");
            }
            Console.ResetColor();
        }
        if (errors.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(L.F("tracker.unreadable_replay_s", errors.Count));
            foreach (var e in errors.Take(5))
            {
                Console.WriteLine($"      {e}");
            }
            Console.ResetColor();
            PrintErrorLogHint();
        }
    }

    /// <summary>Reads the file (even while Fortnite writes it) and parses it on a lowest-priority background thread.</summary>
    private MatchRecord Analyze(FileInfo file, TimeSpan timeout) => Analyze(file, timeout, out _);

    private MatchRecord Analyze(FileInfo file, TimeSpan timeout, out string digest)
    {
        byte[] bytes;
        using (var fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            bytes = new byte[fs.Length];
            fs.ReadExactly(bytes);
        }

        digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        MatchRecord? result = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                using var ms = new MemoryStream(bytes, writable: false);
                // The replays saved on a PC are those of its player: the replay owner is tracked (one profile per account).
                result = new ReplayAnalyzer().Analyze(ms, file.Name, "");
            }
            catch (Exception e)
            {
                failure = e;
            }
        })
        {
            IsBackground = true,
            Priority = ThreadPriority.Lowest,
            Name = "ReplayAnalysis",
        };
        worker.Start();
        if (!worker.Join(timeout))
        {
            throw new TimeoutException(L.S("tracker.analysis_took_too_long"));
        }
        bytes = Array.Empty<byte>();
        ReleaseMemory();
        if (failure != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw(); // keep the original stack
        }
        return result!;
    }

    // ---- Live match ---------------------------------------------------------------------------
    private string? _liveFile;
    private long _liveSize = -1;
    private DateTime _liveParsedUtc = DateTime.MinValue;

    /// <summary>Estimate of the match being played (replay still recorded), or null. Not saved.</summary>
    public MatchRecord? LiveMatch { get; private set; }

    /// <summary>True while a replay is being recorded (a match is in progress).</summary>
    public bool IsLive => _liveFile != null && !_liveNotCounted;

    /// <summary>The replay being recorded is not on the season's map (Creative, OG...): not shown as a match in progress.</summary>
    private bool _liveNotCounted;
    private bool _liveMapKnown;

    private void ClearLive()
    {
        _liveNotCounted = false;
        _liveMapKnown = false;
        _liveFile = null;
        _liveSize = -1;
        LiveMatch = null;
    }

    /// <summary>
    /// Re-reads the replay being recorded when Fortnite has appended data to it (about every 25 s), at most once
    /// every <see cref="Config.LiveIntervalSeconds"/>. Returns true when the live figures changed.
    /// </summary>
    public bool UpdateLive()
    {
        // The newest replay still flagged "live" and written recently (an old one left by a crash is ignored).
        var file = UnprocessedFiles()
            .Where(f => DateTime.UtcNow - f.LastWriteTimeUtc < TimeSpan.FromMinutes(3))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault(f => ReplayHeaderProbe.IsLive(f.FullName) == true);

        if (file == null)
        {
            var had = _liveFile != null;
            // Match over: keep the estimate on screen until the final analysis replaces it, unless it went stale.
            if (had && (!File.Exists(_liveFile) || DateTime.UtcNow - File.GetLastWriteTimeUtc(_liveFile!) > TimeSpan.FromMinutes(5)))
            {
                ClearLive();
                return true;
            }
            return false;
        }

        var started = false;
        if (file.FullName != _liveFile)
        {
            ClearLive();
            _liveFile = file.FullName;
            started = true;
        }

        // The map is in the replay header, readable from the first seconds: a match elsewhere than on the season's map
        // (Creative, OG...) is not a match in progress for the counter.
        if (!_liveMapKnown)
        {
            var map = ReplayHeaderProbe.Map(file.FullName);
            if (map == null && !started)
            {
                return false; // header not written yet: try again at the next check
            }
            _liveMapKnown = map != null;
            _liveNotCounted = map != null && !GameModes.IsSeasonMap(map);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(_liveNotCounted
                ? L.F("tracker.match_in_progress_in_another_mode", L.Stamp, map)
                : L.F("tracker.match_in_progress_its_chests_will", L.Stamp));
            Console.ResetColor();
            if (_liveNotCounted)
            {
                return true;
            }
        }
        if (_liveNotCounted)
        {
            return started;
        }

        // Fortnite writes the encryption key only at the end of the match: until then the data cannot be read,
        // so we only know that a match is in progress (no useless re-reading).
        if (!_config.LiveUpdate || ReplayHeaderProbe.KeyMissing(file.FullName))
        {
            return started;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(10, _config.LiveIntervalSeconds));
        if (file.Length == _liveSize || DateTime.UtcNow - _liveParsedUtc < interval)
        {
            return started;
        }

        MatchRecord record;
        try
        {
            record = Analyze(file, TimeSpan.FromSeconds(60));
        }
        catch (Exception ex)
        {
            _liveParsedUtc = DateTime.UtcNow; // try again at the next interval
            if (Environment.GetEnvironmentVariable("CHESTCOUNTER_DEBUG") is { Length: > 0 })
            {
                Console.Error.WriteLine($"DBG live parse failed: {ex}");
            }
            return started;
        }
        _liveSize = file.Length;
        _liveParsedUtc = DateTime.UtcNow;

        var before = LiveMatch;
        LiveMatch = GameModes.Counts(record) ? record : null; // a match in another mode adds nothing
        var changed = before?.ChestsOpened != LiveMatch?.ChestsOpened || before?.TeamChestsOpened != LiveMatch?.TeamChestsOpened || before?.TreasureFinds.Count != LiveMatch?.TreasureFinds.Count || (before == null) != (LiveMatch == null);
        if (changed && LiveMatch != null)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"{L.Stamp} {L.S("tracker.match_in_progress")}: {L.C(LiveMatch.ChestsOpened, "tracker.chest_2")}"
                + (LiveMatch.TreasureFinds.Count > 0 ? $", {L.C(LiveMatch.TreasureFinds.Count, "tracker.treasure_2")}" : ""));
            Console.ResetColor();
        }
        return changed || started;
    }

    /// <summary>
    /// When the analysis logic changed, re-analyze the replays still on disk (records are replaced, not duplicated).
    /// Must run before any scan. Returns true when existing matches will be re-analyzed (worth telling the player).
    /// </summary>
    public bool UpgradeIfNeeded()
    {
        if (_data.AnalyzerVersion >= ReplayAnalyzer.CurrentVersion)
        {
            return false;
        }

        var hadData = _data.Matches.Count > 0;
        if (_data.AnalyzerVersion < 18)
        {
            ForgetGuessedTreasureNames(_data);
        }
        foreach (var key in _data.ProcessedFiles.Where(kv => kv.Value != "skipped").Select(kv => kv.Key).ToList())
        {
            _data.ProcessedFiles.Remove(key);
        }
        _data.AnalyzerVersion = ReplayAnalyzer.CurrentVersion;
        _store.SaveData(_data);
        return hadData;
    }

    /// <summary>
    /// Version 18: a treasure with no golden chest is no longer named after an item the player held afterwards (it can
    /// be a gizmo already owned, from the gizmo wheel). Replays still on disk are analyzed again; for those already deleted by Fortnite,
    /// the name saved by an older version is dropped here, in the same form the analysis now gives ("Treasure
    /// (unknown type)"). Golden chest prizes and imported treasures keep their names.
    /// </summary>
    private static void ForgetGuessedTreasureNames(TrackerData data)
    {
        foreach (var m in data.Matches.Where(m => m.AnalyzerVersion < 18))
        {
            foreach (var f in m.TreasureFinds.Where(f => f.FromPrizeHandler && !f.FromGoldenChest && f.RawItem.StartsWith("WID_", StringComparison.Ordinal)))
            {
                var start = DateTime.SpecifyKind(m.MatchStartUtc ?? m.AnalyzedAtUtc, DateTimeKind.Utc).ToLocalTime();
                var t = f.ObtainedAtSeconds ?? 0;
                f.Item = TreasureNames.UnknownFr;
                f.RawItem = "GA_TreasureHandler";
                f.PrizeId = $"{TreasureNames.UnknownPrefix}{start:yyyy-MM-dd_HH.mm}@{(int)t / 60}m{(int)t % 60:00}s";
            }
        }
    }

    private void PrintMatch(MatchRecord m, bool updated)
    {
        var total = Math.Max(0, Profiles.Counted(_data).Where(x => Profiles.Key(x) == Profiles.Key(m)).Sum(x => x.ChestsOpened) + Profiles.Manual(_data, Profiles.Key(m)));
        var when = L.Shown(m.MatchStartUtc ?? m.AnalyzedAtUtc);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write($"   {(updated ? "↻" : "✔")} {L.S("tracker.match_of")} {L.DateTimeShort(when)}");
        Console.ResetColor();
        Console.Write($" ({Pretty.Playlist(m.Playlist)}, {Pretty.Placement(m)}){L.S("tracker.text")}");
        Console.ForegroundColor = ConsoleColor.Yellow;
        var destroyed = m.Chests.Count(c => c.Destroyed);
        Console.Write(L.C(m.ChestsOpened, "tracker.chest_2")
            + (destroyed > 0 ? L.T($" (dont {L.C(destroyed, "tracker.text_5")})", $" ({destroyed} destroyed)", $" ({L.C(destroyed, "tracker.text_4")})") : ""));
        Console.ResetColor();
        Console.WriteLine($"  →  {L.S("tracker.total")}{L.S("tracker.text")}{L.N(total)}");

        if (m.TeamChestsOpened > 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            var mates = string.Join(", ", m.TeamChests.Where(x => x.Chests > 0).OrderByDescending(x => x.Chests).Select(x => $"{x.Name} {L.N(x.Chests)}"));
            Console.WriteLine($"   + {L.S("tracker.squad")}{L.S("tracker.text")}{L.C(m.TeamChestsOpened, "tracker.chest")} ({mates})");
            Console.ResetColor();
        }
        if (m.VehicleChestsMissing)
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine(L.F("tracker.fortnite_did_not_record_what_your", m.UnrecordedVehicleLoot));
            Console.ResetColor();
        }

        foreach (var find in m.TreasureFinds)
        {
            Console.ForegroundColor = find.FromGoldenChest ? ConsoleColor.Yellow : ConsoleColor.Magenta;
            Console.WriteLine($"   {(find.FromGoldenChest ? "★★" : "★")} {L.S("tracker.treasure_obtained")}{find.DisplayName} ({Pretty.Obtained(find)})");
            if (!find.SourceIsChest)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine(L.F("tracker.obtained_other_than_from_a_chest", find.SourceLabel));
            }
            Console.ResetColor();
        }
        if (m.TeamTreasureFinds.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkMagenta;
            Console.WriteLine(L.T($"   + {L.C(m.TeamTreasureFinds.Count, "tracker.text_3")} par l'équipe (estimation, voir le rapport)",
                $"   + {L.C(m.TeamTreasureFinds.Count, "tracker.treasure")} found by the team (estimate, see the report)",
                $"   + {L.C(m.TeamTreasureFinds.Count, "tracker.text_2")} por el equipo (estimación, ver el informe)"));
            Console.ResetColor();
        }
    }

    /// <summary>Totals of the profile shown.</summary>
    public void PrintSummary()
    {
        var profile = Profiles.Current(_data, _config);
        var view = Profiles.View(_data, _config);
        var matches = view.Matches;
        var chests = view.CountedChests;
        var treasures = matches.Sum(m => m.TreasureFinds.Count);
        var sb = new StringBuilder();
        if (profile != null)
        {
            sb.Append($"{profile.Name}   |   ");
        }
        sb.Append(L.F("tracker.matches_chests_treasures", L.N(matches.Count), L.N(view.TotalChests), L.N(treasures)));
        if (view.TeamChests > 0)
        {
            sb.Append($"   |   {L.S("tracker.squad")}{L.S("tracker.text")}{L.N(view.SquadChests)}");
        }
        if (matches.Count > 0)
        {
            var avg = ((double)chests / matches.Count).ToString("F1", L.Culture);
            sb.Append(L.F("tracker.average_match", avg));
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  " + sb);
        Console.ResetColor();
    }
}

/// <summary>Reads just enough of the replay file header to know whether the match is still being recorded.</summary>
public static class ReplayHeaderProbe
{
    /// <summary>
    /// The map of the match (e.g. /Delilah/Maps/Delilah_Terrain), from the header chunk: written at the start of the
    /// recording, never encrypted. Null when it cannot be read (yet).
    /// </summary>
    public static string? Map(string path)
    {
        try
        {
            byte[] bytes;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                // The header is the first chunk: a few kilobytes are enough.
                bytes = new byte[Math.Min(fs.Length, 256 * 1024)];
                fs.ReadExactly(bytes);
            }
            using var ms = new MemoryStream(bytes, writable: false);
            var reader = new FortniteReplayReader.ReplayReader(null, Unreal.Core.Models.Enums.ParseMode.EventsOnly);
            var replay = reader.ReadReplay(ms);
            return replay.Header?.LevelNamesAndTimes?.Select(l => l.Item1).FirstOrDefault(l => !string.IsNullOrEmpty(l));
        }
        catch
        {
            return null;
        }
    }

    private const uint FileMagic = 0x1CA2E27F;

    /// <summary>
    /// True when the replay is encrypted and its key is not written yet. Fortnite writes the real key only when
    /// the match ends (all zeros before): the data of a match in progress cannot be read.
    /// </summary>
    public static bool KeyMissing(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var br = new BinaryReader(fs);
            if (br.ReadUInt32() != FileMagic) return true;
            var fileVersion = br.ReadUInt32();
            if (fileVersion < 6) return false; // versions before encryption have no key
            if (fileVersion >= 7)
            {
                var count = br.ReadInt32();
                if (count < 0 || count > 64) return true;
                fs.Seek(count * 20L, SeekOrigin.Current);
            }
            fs.Seek(12, SeekOrigin.Current);
            var len = br.ReadInt32();
            fs.Seek(len < 0 ? -2L * len : len, SeekOrigin.Current);
            br.ReadUInt32(); // bIsLive
            br.ReadInt64(); // timestamp
            br.ReadUInt32(); // compressed
            if (br.ReadUInt32() == 0) return false; // not encrypted
            var keyLen = br.ReadInt32();
            if (keyLen is not (16 or 24 or 32)) return true;
            var key = br.ReadBytes(keyLen);
            return key.Length != keyLen || key.All(b => b == 0);
        }
        catch
        {
            return true;
        }
    }

    public static bool? IsLive(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var br = new BinaryReader(fs);
            if (br.ReadUInt32() != FileMagic)
            {
                return null;
            }

            var fileVersion = br.ReadUInt32();
            if (fileVersion >= 7)
            {
                var count = br.ReadInt32();
                if (count < 0 || count > 64)
                {
                    return null;
                }
                fs.Seek(count * 20L, SeekOrigin.Current);
            }

            br.ReadUInt32(); // LengthInMS
            br.ReadUInt32(); // NetworkVersion
            br.ReadUInt32(); // Changelist

            var len = br.ReadInt32(); // FriendlyName (FString)
            if (len < 0)
            {
                fs.Seek(-2L * len, SeekOrigin.Current);
            }
            else
            {
                fs.Seek(len, SeekOrigin.Current);
            }

            return br.ReadUInt32() != 0;
        }
        catch
        {
            return null;
        }
    }
}
