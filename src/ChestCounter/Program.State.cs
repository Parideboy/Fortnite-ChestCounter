using System.Collections.Concurrent;
using ChestCounter;

/// <summary>
/// What the counter shares between its main loop (<c>Program.cs</c>, top-level statements) and the other files: the
/// variables of the top-level statements cannot be seen from there, so they are fields of the class the compiler builds
/// for them (<c>Program</c>). They are assigned at the same point of the startup as before, so the order is unchanged.
/// </summary>
partial class Program
{
    private static string? dataDir;       // --data, or the default data folder
    private static Store store = null!;
    private static Config config = null!;
    private static TrackerData data = null!;
    private static Tracker tracker = null!;
    private static string appName = "";
    private static bool auto;             // opened by the standby when Fortnite started: closes itself after Fortnite

    private static bool quit;
    private static bool restart;          // a new version was installed: the counter starts again
    private static bool uninstalled;      // "uninstall": a script deletes the exe once the counter has quit
    private static AutoResetEvent wake = null!;
    private static ActivityLog log = null!;                                 // the console output, shown in the "Activity"
    private static UpdateInfo? update;                                      // a new version found on GitHub
    private static bool updateAnnounced;
    private static bool showWhatsNew;
    private static bool imagesAdded;                                        // pictures downloaded: the report is rewritten

    private static bool replaysHintShown;                                   // "no replay recorded" said once
    private static DateTime? fortniteSeenAt;                                // when Fortnite was first seen running this session
    private static DateTime startedAt;
    private static DateTime? autoCloseAt;
    private static DateTime? fortniteClosedSince;
    private static FileSystemWatcher? watcher;
    private static bool watcherFired;                                       // a replay file just changed
    private static DateTime nextScan;

    private static bool guiWindowed;      // the page is shown in the counter's own window (WebView2), not in a browser
    private static ConcurrentQueue<Action> guiActions = null!;
    private static object? lastGuiState;  // sent again when the state cannot be built (history being written)
    private static bool welcome;
}
