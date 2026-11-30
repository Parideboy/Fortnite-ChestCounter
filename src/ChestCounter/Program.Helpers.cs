using System.Diagnostics;
using ChestCounter;

/// <summary>Small helpers of the counter: one instance at a time, low priority, opening a file or a page.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements).</remarks>
partial class Program
{
    static bool AcquireInstance(Mutex m, TimeSpan wait)
    {
        try
        {
            return m.WaitOne(wait);
        }
        catch (AbandonedMutexException)
        {
            return true; // the previous instance was killed: it is ours now
        }
    }

    /// <summary>
    /// Analyzes one replay and writes, in the data folder, why each chest near the player was counted or not (no
    /// player name in it: it is meant to be attached to a bug report). Opens the file and prints its path.
    /// </summary>
    static int Diagnose(string replayPath, string dataFolder)
    {
        try
        {
            var analyzer = new ReplayAnalyzer { Diagnose = true };
            MatchRecord match;
            using (var fs = new FileStream(replayPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                match = analyzer.Analyze(fs, Path.GetFileName(replayPath), "");
            }

            var lines = new List<string>
            {
                $"Chest Counter {AppInfo.VersionText}, analyzer {ReplayAnalyzer.CurrentVersion}",
                $"Replay {Path.GetFileName(replayPath)}: {match.Playlist}, Fortnite {match.GameVersion}, {match.DurationSeconds} s, placement {match.Placement}",
                $"Chests counted: {match.ChestsOpened}",
                "",
            };
            lines.AddRange(analyzer.Diagnosis);
            var output = Path.Combine(dataFolder, $"diagnosis-{Path.GetFileNameWithoutExtension(replayPath)}.txt");
            Directory.CreateDirectory(dataFolder);
            File.WriteAllLines(output, lines);
            Console.WriteLine(output);
            try { Process.Start(new ProcessStartInfo(output) { UseShellExecute = true })?.Dispose(); } catch { }
            return 0;
        }
        catch (Exception e)
        {
            ErrorLog.Write("Diagnose", e);
            Console.Error.WriteLine($"{replayPath}: {e.Message}");
            return 1;
        }
    }

    // Below-normal priority + Windows 11 "efficiency mode" (EcoQoS): the game always comes first.
    static void LowerPriority()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        try { EcoQos.Enable(); } catch { }
    }
}
