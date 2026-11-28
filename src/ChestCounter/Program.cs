using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using ChestCounter;

// --standby: the invisible process that waits for Fortnite to start ("open with Fortnite"). No console, nothing else.
if (args.Contains("--standby"))
{
    var dataIndex = Array.IndexOf(args, "--data");
    return OperatingSystem.IsWindows()
        ? FortniteWatch.RunStandby(dataIndex >= 0 && dataIndex + 1 < args.Length ? args[dataIndex + 1] : Store.DefaultFolder())
        : 1;
}

// The counter is a window (graphical interface). The command line options write into the terminal they come from.
var gui = !args.Any(a => a is "--once" or "--help" or "-h" or "--overlay-preview");
if (OperatingSystem.IsWindows() && !gui)
{
    NativeConsole.Ensure(attachToParent: true);
}
try { Console.OutputEncoding = Encoding.UTF8; } catch { /* no console (graphical interface) */ }

// A crash must not close the window before the message can be read (the exe is usually double-clicked).
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    ErrorLog.Write("Crash", e.ExceptionObject);
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine();
    Console.WriteLine(L.T("Erreur inattendue : ", "Unexpected error: ", "Error inesperado: ", "予期しないエラー: ") + e.ExceptionObject);
    Console.ResetColor();
    if (!Console.IsInputRedirected)
    {
        Console.WriteLine(L.T("Appuie sur une touche pour fermer.", "Press any key to close.", "Pulsa una tecla para cerrar.", "何かキーを押すと閉じます。"));
        try { Console.ReadKey(intercept: true); } catch { }
    }
};

// ---- Arguments ---------------------------------------------------------------------------
string? demosArg = null, langArg = null;
var once = false;
var reset = false;
var afterUpdate = false;   // restarted by the updater: waits for the previous instance to quit
string? previewPath = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--data": dataDir = args[++i]; break;
        case "--demos": demosArg = args[++i]; break;
        case "--lang": langArg = args[++i]; break;
        case "--once": once = true; break;
        case "--reset-config": reset = true; break;
        case "--overlay-preview": previewPath = args[++i]; break;
        case "--auto": auto = true; break;
        case "--after-update": afterUpdate = true; break;
        case "--gui": case "--console": break; // shortcuts of earlier versions: the window is the only interface now
        case "-h":
        case "--help":
            var langIndex = Array.IndexOf(args, "--lang");
            L.Set(langIndex >= 0 && langIndex + 1 < args.Length ? L.Normalize(args[langIndex + 1]) ?? L.SystemDefault : L.SystemDefault);
            Console.WriteLine(L.T("""
                Compteur de coffres Fortnite

                Options :
                  --lang <fr|en|es|ja>   langue de l'outil (français, anglais, espagnol ou japonais)
                  --demos <dossier>   dossier des replays (par défaut %LOCALAPPDATA%\FortniteGame\Saved\Demos)
                  --data <dossier>    dossier des données (par défaut %APPDATA%\ChestCounter)
                  --once              analyse les replays terminés puis quitte
                  --reset-config      repose les questions de configuration
                  --overlay-preview <fichier.png>   enregistre des aperçus de l'overlay puis quitte
                """, """
                Fortnite Chest Counter

                Options:
                  --lang <fr|en|es|ja>   language of the tool (French, English, Spanish or Japanese)
                  --demos <folder>    replays folder (default %LOCALAPPDATA%\FortniteGame\Saved\Demos)
                  --data <folder>     data folder (default %APPDATA%\ChestCounter)
                  --once              analyze the finished replays, then quit
                  --reset-config      ask the setup questions again
                  --overlay-preview <file.png>   save previews of the overlay, then quit
                """, """
                Contador de cofres de Fortnite

                Opciones:
                  --lang <fr|en|es|ja>   idioma de la herramienta (francés, inglés, español o japonés)
                  --demos <carpeta>   carpeta de repeticiones (por defecto %LOCALAPPDATA%\FortniteGame\Saved\Demos)
                  --data <carpeta>    carpeta de datos (por defecto %APPDATA%\ChestCounter)
                  --once              analiza las repeticiones terminadas y sale
                  --reset-config      vuelve a hacer las preguntas de configuración
                  --overlay-preview <archivo.png>   guarda vistas previas del overlay y sale
                """, """
                Fortnite 宝箱カウンター

                オプション:
                  --lang <fr|en|es|ja>   使用言語（フランス語、英語、スペイン語、日本語）
                  --demos <folder>    リプレイフォルダー（既定: %LOCALAPPDATA%\FortniteGame\Saved\Demos）
                  --data <folder>     データフォルダー（既定: %APPDATA%\ChestCounter）
                  --once              終了済みのリプレイを解析して終了
                  --reset-config      初期設定をやり直す
                  --overlay-preview <file.png>   オーバーレイのプレビューを保存して終了
                """));
            return 0;
    }
}

dataDir ??= Store.DefaultFolder();
var store = new Store(dataDir);
ErrorLog.FilePath = store.ErrorLogPath;

// One instance at a time: two would count the same matches and fight over the shortcuts.
using var instance = new Mutex(false, AppInfo.InstanceMutexFor(dataDir));
if (previewPath == null && !AcquireInstance(instance, afterUpdate ? TimeSpan.FromSeconds(20) : TimeSpan.Zero))
{
    if (auto)
    {
        return 0; // opened with Fortnite while the player had already opened it: nothing to do
    }
    // Started again by the player: the counter already open comes to the front instead (versions from 1.5 on).
    if (OperatingSystem.IsWindows() && EventWaitHandle.TryOpenExisting(AppInfo.ShowEventFor(dataDir), out var show))
    {
        NativeConsole.AllowOthersToTakeForeground();
        show.Set();
        show.Dispose();
        return 0;
    }
    // An older version is open (it cannot be brought to the front): say where it is.
    L.Set(store.LoadConfig()?.Language ?? L.SystemDefault);
    var alreadyOpen = L.T("Le compteur de coffres est déjà ouvert : regarde dans la barre des tâches.",
        "The chest counter is already open: look in the taskbar.",
        "El contador de cofres ya está abierto: búscalo en la barra de tareas.");
    if (gui && OperatingSystem.IsWindows())
    {
        System.Windows.Forms.MessageBox.Show(alreadyOpen, "Chest Counter", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
    }
    else
    {
        Console.WriteLine(alreadyOpen);
    }
    return 0;
}

// ---- Configuration -----------------------------------------------------------------------
config = reset ? null : store.LoadConfig();
var firstRun = config == null;
var previousLanguage = reset ? store.LoadConfig()?.Language : null;
config ??= new Config();

// Language: --lang, else the saved choice, else the language of Windows (changed in the settings).
if (langArg != null)
{
    config.Language = L.Normalize(langArg) ?? config.Language;
}
if (L.Normalize(config.Language) == null)
{
    config.Language = L.Normalize(previousLanguage) ?? L.SystemDefault;
}
L.Set(config.Language);
config.ApplyTimeSettings();
appName = L.T("Compteur de coffres Fortnite", "Fortnite Chest Counter", "Contador de cofres de Fortnite", "Fortnite 宝箱カウンター");

if (demosArg != null) config.DemosFolder = demosArg;
var defaultDemos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FortniteGame", "Saved", "Demos");
if (string.IsNullOrWhiteSpace(config.DemosFolder))
{
    config.DemosFolder = defaultDemos;
}

if (previewPath != null)
{
    // Development: draws the overlay off-screen and saves it as PNG (idle + match in progress), then quits.
    var previewData = Profiles.View(store.LoadData(), config);
    // In memory only: the 3 latest matches count as "this session", to show a realistic session line.
    foreach (var m in previewData.Matches.OrderByDescending(m => m.MatchStartUtc ?? m.AnalyzedAtUtc).Take(3))
    {
        m.MatchStartUtc = DateTime.UtcNow;
    }
    if (!OperatingSystem.IsWindows())
    {
        return 1;
    }
    NativeOverlay.SetAppearance(config.OverlaySize, config.OverlayOpacity);
    // Locked, as in game. Each style in its three states: idle, match in progress, live count.
    NativeOverlay.Start(-20000, -20000, true, (_, _) => { }, _ => { });
    var fakeLive = new MatchRecord { ChestsOpened = 12, TreasureFinds = { new TreasureFind { Item = "Trésor" } } };
    foreach (var style in NativeOverlay.Styles)
    {
        NativeOverlay.SetStyle(style);
        foreach (var (suffix, live, inProgress) in new[] { ("-idle", (MatchRecord?)null, false), ("-inprogress", null, true), ("-live", fakeLive, true) })
        {
            NativeOverlay.Update(OverlayModel.Build(previewData, live, inProgress, config.ShowSquadTotal));
            Thread.Sleep(600);
            var name = Path.GetFileNameWithoutExtension(previewPath) + (style == "classic" ? "" : "-" + style) + suffix + ".png";
            var file = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(previewPath)) ?? ".", name);
            Console.WriteLine(NativeOverlay.Snapshot(file) ? L.T($"Aperçu : {file}", $"Preview: {file}", $"Vista previa: {file}", $"プレビュー: {file}") : L.T($"Échec de la capture : {file}", $"Capture failed: {file}", $"Error de captura: {file}", $"画像の保存に失敗しました: {file}"));
        }
    }
    return 0;
}

LowerPriority();
data = store.LoadData();
tracker = new Tracker(store, config, data);
// Before any scan: otherwise replays analyzed during the setup would be analyzed a second time right after.
var reanalyzing = tracker.UpgradeIfNeeded();

store.SaveConfig(config);

// Treasure hunt data (content.json: weeks, prize ids, odds, Treasure Hours, notices): the newest copy kept in the data
// folder, until the one on GitHub is read below. Pictures of the treasure collection: local copies (downloaded once).
TreasureCatalog.LoadCached(store.Folder);
TreasureImages.Folder = Path.Combine(store.Folder, "images");

// ---- Command line: analyze once and quit ---------------------------------------------------
if (once)
{
    Console.WriteLine($"{appName} {AppInfo.VersionText}");
    TreasureCatalog.RefreshAsync(store.Folder).Wait(TimeSpan.FromSeconds(20));
    if (TreasureImages.Missing())
    {
        TreasureImages.DownloadMissingAsync().Wait(TimeSpan.FromSeconds(30));
    }
    tracker.Scan(ignoreQuietPeriod: true);
    ReportWriter.WriteAll(store, config, data);
    tracker.PrintSummary();
    Console.WriteLine(L.T($"  Rapport : {store.ReportPath}", $"  Report: {store.ReportPath}", $"  Informe: {store.ReportPath}", $"  レポート: {store.ReportPath}"));
    return 0;
}

// ---- Main loop -----------------------------------------------------------------------------
// The window shows the state of the counter (GuiState) and sends the player's choices (GuiAction), run here.
// What the counter prints goes to the "Activity" of the home tab (captured from Console.Out).
quit = false;
restart = false;
replaysHintShown = false;     // "no replay recorded" said once
fortniteSeenAt = null;  // when Fortnite was first seen running this session
startedAt = DateTime.UtcNow;
uninstalled = false;      // "uninstall": a script deletes the exe once the counter has quit
wake = new AutoResetEvent(false);
log = new ActivityLog();
update = null;
updateAnnounced = false;
showWhatsNew = !firstRun && config.LastVersion != AppInfo.VersionText;
// Coming from the console versions (before 1.5): their "minimize to the notification area" was on by default and is
// saved in every config. The window starts with the taskbar, like a new install; the setting is in Settings.
// Done once: the version is saved now (what's new stays on the home tab for this session).
if (!firstRun && (!Version.TryParse(config.LastVersion, out var lastVersion) || lastVersion < new Version(1, 5)))
{
    config.MinimizeToTray = false;
    config.LastVersion = AppInfo.VersionText;
    store.SaveConfig(config);
}
if (!showWhatsNew && config.LastVersion != AppInfo.VersionText)
{
    config.LastVersion = AppInfo.VersionText;
    store.SaveConfig(config);
}
autoCloseAt = null;
fortniteClosedSince = null;
watcher = null;
watcherFired = false;
nextScan = DateTime.UtcNow.AddSeconds(2);

Console.SetOut(log); // what the counter prints goes to the "Activity" of the window

if (reanalyzing)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(L.T("Nouvelle version de l'analyse : les replays encore présents vont être réanalysés (sans doublon).",
        "New analysis version: the replays still on disk will be analyzed again (no duplicates).",
        "Nueva versión del análisis: las repeticiones del disco se analizarán de nuevo (sin duplicados).", "解析機能が更新されました。保存されているリプレイを再解析します（重複集計はしません）。"));
    Console.ResetColor();
}

if (config.ShowOverlay)
{
    StartOverlay();
}

if (OperatingSystem.IsWindows())
{
    Updater.CleanupOld();
    if (config.StartWithFortnite)
    {
        FortniteWatch.Apply(true, dataDir); // follows the exe if it was moved or updated, and restarts the standby
    }
    if (Process.GetProcessesByName("ChestTracker") is { Length: > 0 } oldTool)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(L.T("L'ancienne version (ChestTracker.exe) est encore ouverte : ferme-la, sinon les deux comptent en même temps.",
            "The old version (ChestTracker.exe) is still open: close it, otherwise both count at the same time.",
            "La versión antigua (ChestTracker.exe) sigue abierta: ciérrala, si no las dos cuentan a la vez.", "旧バージョン（ChestTracker.exe）がまだ起動しています。同時に集計されるため、旧バージョンを閉じてください。"));
        Console.ResetColor();
        foreach (var p in oldTool) p.Dispose();
    }
}

// Nothing to read yet: explain why, so that a new user is not left wondering.
if (!tracker.ReplayFiles().Any())
{
    Console.ForegroundColor = ConsoleColor.DarkYellow;
    Console.WriteLine(Directory.Exists(config.DemosFolder)
        ? L.T("Aucun replay pour l'instant : c'est normal si tu n'as pas encore joué depuis que les replays sont activés.",
              "No replay yet: that is expected if you have not played since replays were turned on.",
              "Aún no hay repeticiones: es normal si no has jugado desde que activaste las repeticiones.", "リプレイがまだありません。リプレイを有効にしてから一度もプレイしていない場合は正常です。")
        : L.T("Le dossier des replays n'existe pas encore : Fortnite le crée à la première partie enregistrée.",
              "The replays folder does not exist yet: Fortnite creates it with the first recorded match.",
              "La carpeta de repeticiones aún no existe: Fortnite la crea con la primera partida grabada.", "リプレイフォルダーがまだありません。Fortniteで初めて試合を録画すると作成されます。"));
    Console.WriteLine(L.T("Vérifie dans Fortnite : Paramètres → Jeu → Rediffusions → Enregistrer les rediffusions.",
        "Check in Fortnite: Settings → Game → Replays → Record Replays.",
        "Compruébalo en Fortnite: Ajustes → Juego → Repeticiones → Grabar repeticiones."));
    Console.ResetColor();
}

// Replays left from earlier (first launch, new analysis version): they are analyzed by the main loop, once the window
// is open. Meanwhile the report shows a loading card and the home tab a progress bar.
var backlog = tracker.BacklogCount();
if (backlog > 1)
{
    ReportWriter.Progress = new ScanProgress(0, backlog);
}
ReportWriter.WriteAll(store, config, data);
UpdateOverlay(store, config, data, tracker.LiveMatch, tracker.IsLive);

// The first time, the pictures of the treasure collection (always: the report needs them). Then a new version on
// GitHub (checked in the background, unless the updates are off).
// content.json is read from GitHub at each start, then every 2 hours (a few kilobytes): new weeks, prize ids, Treasure
// Hours and notices (a known problem...) without a new version of the tool, even for a counter left open all day.
// Always, like the pictures: it is only data.
imagesAdded = false;
_ = Task.Run(async () =>
{
    while (!Volatile.Read(ref quit))
    {
        var changed = await TreasureCatalog.RefreshAsync(store.Folder);
        if (TreasureImages.Missing() && await TreasureImages.DownloadMissingAsync() > 0)
        {
            changed = true;
        }
        if (changed)
        {
            Volatile.Write(ref imagesAdded, true); // the report is written again by the main loop
            wake.Set();
        }
        await Task.Delay(TimeSpan.FromHours(2));
    }
});
if (config.UpdateMode != "off")
{
    _ = Task.Run(async () =>
    {
        var found = await Updater.CheckAsync();
        if (found != null)
        {
            Volatile.Write(ref update, found);
            wake.Set();
        }
    });
}

Console.CancelKeyPress += (_, e) => { e.Cancel = true; quit = true; wake.Set(); };

// Graphical interface: the local page, opened now (not when opened with Fortnite: the game keeps the screen).
GuiServer? guiServer = null;
guiWindowed = false; // the page is shown in the counter's own window (WebView2), not in a browser
guiActions = new ConcurrentQueue<Action>();
lastGuiState = null;
welcome = firstRun;
if (gui)
{
    guiServer = new GuiServer(GuiState, GuiAction, store.Folder, store.ReportPath, store.OverlayPath);
    guiServer.Start();
    if (Environment.GetEnvironmentVariable("CHESTCOUNTER_GUI_URL_FILE") is { Length: > 0 } urlFile)
    {
        File.WriteAllText(urlFile, guiServer.Url); // development: the address is written instead of opening a window
    }
    else if (OperatingSystem.IsWindows() && GuiWindow.Available())
    {
        // The counter's own window: the close button asks before stopping it, minimizing goes to the taskbar or the tray.
        guiWindowed = true;
        GuiWindow.MinimizeToTray = config.MinimizeToTray;
        // CHESTCOUNTER_GUI_TAB (development): the tab the window opens on.
        var startUrl = guiServer.Url + "&w=1" + (Environment.GetEnvironmentVariable("CHESTCOUNTER_GUI_TAB") is { Length: > 0 } startTab ? "#" + startTab : "");
        GuiWindow.Start(startUrl, Path.Combine(store.Folder, "webview"), $"{appName} {AppInfo.VersionText}", startHidden: auto,
            quit: () => { quit = true; wake.Set(); },
            closeQuestion: () => L.T("Fermer le compteur de coffres ?\n\nTes prochaines parties ne seront comptées qu'à sa prochaine ouverture.",
                "Close the chest counter?\n\nYour next matches will only be counted when it is opened again.",
                "¿Cerrar el contador de cofres?\n\nTus próximas partidas solo se contarán cuando se vuelva a abrir."),
            closeTitle: () => appName,
            openText: () => L.T("Ouvrir", "Open", "Abrir"),
            quitText: () => L.T("Fermer le compteur", "Close the counter", "Cerrar el contador"),
            trayNotice: () => L.T("Le compteur continue de compter dans la zone de notification, à côté de l'horloge, en bas à droite de la barre des tâches (icône du coffre, parfois derrière la petite flèche ^). Clique dessus pour le rouvrir.",
                "The counter keeps counting in the notification area, next to the clock, at the bottom right of the taskbar (chest icon, sometimes behind the small ^ arrow). Click it to open it again.",
                "El contador sigue contando en el área de notificación, junto al reloj, abajo a la derecha de la barra de tareas (icono del cofre, a veces detrás de la pequeña flecha ^). Haz clic en él para volver a abrirlo."));
    }
    else if (!auto)
    {
        guiServer.Open(); // no WebView2 on this PC: the page in a browser window
    }
}

// Launched a second time: the window comes to the front (and out of the tray), or the page opens again.
if (OperatingSystem.IsWindows())
{
    var showMe = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.ShowEventFor(dataDir));
    new Thread(() =>
    {
        while (showMe.WaitOne())
        {
            if (guiWindowed && OperatingSystem.IsWindows())
            {
                GuiWindow.Restore();
            }
            else
            {
                guiServer?.Open();
            }
            if (autoCloseAt != null)
            {
                autoCloseAt = null; // the player wants it: it stays open after Fortnite
                auto = false;
            }
            wake.Set();
        }
    }) { IsBackground = true, Name = "ShowRequests" }.Start();
}

WatchReplays();

// During a long scan, the window's actions (welcome card, settings…) are run between two replays.
tracker.BetweenFiles = () =>
{
    while (!quit && guiActions.TryDequeue(out var pending))
    {
        pending();
    }
};
tracker.StopRequested = () => quit;

nextScan = DateTime.UtcNow.AddSeconds(backlog > 0 ? 1 : 2);
var reportWeek = TreasureCatalog.ShownWeek(DateTime.UtcNow)?.Number;
while (!quit)
{
    if (DateTime.UtcNow >= nextScan)
    {
        try
        {
            tracker.Scan();
            if (ReportWriter.Progress != null)
            {
                // The replays left at startup are read (a batch clears it itself, a single replay does not).
                ReportWriter.Progress = null;
                ReportWriter.WriteAll(store, config, data);
            }
            AnnounceNewProfiles();
            // Match in progress: re-read the replay being recorded (throttled inside).
            tracker.UpdateLive();
            UpdateOverlay(store, config, data, tracker.LiveMatch, tracker.IsLive);
        }
        catch (Exception ex)
        {
            Console.WriteLine(L.T($"Erreur pendant la surveillance : {ex.Message}", $"Error while watching: {ex.Message}", $"Error durante la vigilancia: {ex.Message}", $"監視中にエラーが発生しました: {ex.Message}"));
        }
        // A replay being written: check again soon. Otherwise only a safety scan once a minute.
        nextScan = DateTime.UtcNow.AddSeconds(tracker.IsFinishing ? 2 : tracker.HasPending ? 15 : (watcher != null && !auto ? 60 : 10));
        if (watcher == null && Directory.Exists(config.DemosFolder))
        {
            WatchReplays(); // Fortnite just created the folder (first recorded match)
        }
        CheckReplaysRecorded();
    }

    if (auto && OperatingSystem.IsWindows())
    {
        CheckAutoClose();
    }

    // A new treasure week (Sunday): the chances of the weekly treasures start again from that week's chests, even for
    // a counter left open with no match played.
    var shownWeek = TreasureCatalog.ShownWeek(DateTime.UtcNow)?.Number;
    if (shownWeek != reportWeek)
    {
        reportWeek = shownWeek;
        ReportWriter.WriteAll(store, config, data);
    }

    if (Volatile.Read(ref imagesAdded))
    {
        imagesAdded = false;
        ReportWriter.WriteAll(store, config, data); // the report shows the pictures just downloaded
    }

    var pendingUpdate = Volatile.Read(ref update);
    if (pendingUpdate != null && !updateAnnounced)
    {
        var idle = !tracker.IsLive && !tracker.HasPending && !tracker.IsFinishing;
        if (config.UpdateMode == "auto")
        {
            if (idle && AppInfo.ExePath != null)
            {
                updateAnnounced = true;
                InstallUpdate(pendingUpdate);
            }
        }
        else
        {
            updateAnnounced = true;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(L.T($"Nouvelle version {pendingUpdate.Version.ToString(3)} disponible : ses nouveautés sont affichées dans l'accueil.",
                $"New version {pendingUpdate.Version.ToString(3)} available: what's new is shown on the home tab.",
                $"Nueva versión {pendingUpdate.Version.ToString(3)} disponible: las novedades se muestran en el inicio."));
            Console.ResetColor();
        }
    }

    if (quit)
    {
        break;
    }

    // Sleep until something happens (file change, action from the window) or the next scheduled scan.
    var wait = nextScan - DateTime.UtcNow;
    if (wait > TimeSpan.Zero && wake.WaitOne(wait))
    {
        // A file change: check again within 2 s (the readiness checks decide when a replay is complete).
        if (!quit && watcherFired)
        {
            watcherFired = false;
            nextScan = DateTime.UtcNow.AddSeconds(2) < nextScan ? DateTime.UtcNow.AddSeconds(2) : nextScan;
        }
    }

    while (!quit && guiActions.TryDequeue(out var guiAction))
    {
        guiAction();
    }
}

watcher?.Dispose();
if (OperatingSystem.IsWindows())
{
    NativeOverlay.Stop();
    if (guiWindowed)
    {
        GuiWindow.Close();
    }
}


if (restart && !uninstalled && AppInfo.ExePath is { } newExe)
{
    try { instance.ReleaseMutex(); } catch { }
    var restartArgs = string.Join(" ", args.Where(a => a is not ("--after-update" or "--reset-config"))
        .Select(a => a.Contains(' ') ? $"\"{a}\"" : a).Append("--after-update"));
    Process.Start(new ProcessStartInfo(newExe, restartArgs) { UseShellExecute = true })?.Dispose();
}
return 0;
