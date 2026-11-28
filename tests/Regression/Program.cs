using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using ChestCounter;
using FortniteReplayReader.Models;
using Unreal.Core;
using Unreal.Core.Exceptions;
using Unreal.Core.Models;

var failures = new List<string>();
var passed = 0;
void Check(string name, Action action)
{
    try { action(); Console.WriteLine($"PASS {name}"); passed++; }
    catch (Exception e) { failures.Add(name); Console.WriteLine($"FAIL {name}: {e.GetBaseException().Message}"); }
}
void Assert(bool value, string message) { if (!value) throw new Exception(message); }

byte[] Header(byte[] key, bool live = false, bool encrypted = true)
{
    using var ms = new MemoryStream();
    using var w = new System.IO.BinaryWriter(ms, Encoding.UTF8, true);
    w.Write(0x1CA2E27Fu); w.Write(7u); w.Write(0); // custom versions
    w.Write(1000u); w.Write(0u); w.Write(0u);
    w.Write(1); w.Write((byte)0); // FString
    w.Write(live ? 1u : 0u); w.Write(DateTime.UtcNow.ToBinary());
    w.Write(0u); w.Write(encrypted ? 1u : 0u); w.Write(key.Length); w.Write(key);
    return ms.ToArray();
}

foreach (var live in new[] { false, true })
foreach (var key in new[] { Array.Empty<byte>(), new byte[32], new byte[] { 1, 2, 3 } })
    Check($"Reject missing/invalid header key live={live} length={key.Length}", () =>
    {
        var reader = new ProbeReader();
        using var archive = new Unreal.Core.BinaryReader(Header(key, live).AsMemory());
        try { reader.ReadReplayInfo(archive); throw new Exception("Invalid encryption key was accepted"); }
        catch (InvalidReplayException e) { Assert(e.Message.Contains("key", StringComparison.OrdinalIgnoreCase), "Explain missing encryption key"); }
    });

var validKey = Enumerable.Range(1, 32).Select(x => (byte)x).ToArray();
Check("Accept valid encrypted header", () =>
{
    var reader = new ProbeReader();
    using var archive = new Unreal.Core.BinaryReader(Header(validKey).AsMemory());
    reader.ReadReplayInfo(archive);
});
Check("Accept unencrypted header without key", () =>
{
    var reader = new ProbeReader();
    using var archive = new Unreal.Core.BinaryReader(Header(Array.Empty<byte>(), encrypted: false).AsMemory());
    reader.ReadReplayInfo(archive);
});
Check("AES ECB PKCS7 valid payload round trip", () =>
{
    var plain = Encoding.UTF8.GetBytes("Replay payload with valid encryption key");
    using var aes = Aes.Create(); aes.Key = validKey;
    var encrypted = aes.EncryptEcb(plain, PaddingMode.PKCS7);
    var reader = new ProbeReader(); reader.SetInfo(true, validKey);
    using var input = new Unreal.Core.BinaryReader(encrypted.AsMemory());
    using var output = reader.Decrypt(input, encrypted.Length);
    Assert(output.ReadBytes(plain.Length).SequenceEqual(plain), "Valid encrypted payload changed");
});
Check("Unencrypted payload passes through", () =>
{
    var plain = new byte[] { 1, 2, 3, 4, 5 };
    var reader = new ProbeReader(); reader.SetInfo(false, Array.Empty<byte>());
    using var input = new Unreal.Core.BinaryReader(plain.AsMemory());
    using var output = reader.Decrypt(input, plain.Length);
    Assert(output.ReadBytes(plain.Length).SequenceEqual(plain), "Unencrypted payload changed");
});
Check("Decrypt guard rejects zero key before AES", () =>
{
    var reader = new ProbeReader(); reader.SetInfo(true, new byte[32]);
    using var input = new Unreal.Core.BinaryReader(new byte[16].AsMemory());
    try { using var output = reader.Decrypt(input, 16); throw new Exception("Zero key reached AES"); }
    catch (InvalidReplayException) { Assert(input.Position == 0, "Guard consumed encrypted bytes"); }
});

var testFolder = Path.Combine(Path.GetTempPath(), "ChestCounterRegression-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testFolder);
try
{
    var demos = Path.Combine(testFolder, "Demos"); Directory.CreateDirectory(demos);
    var store = new Store(Path.Combine(testFolder, "Data"));
    var config = new Config { DemosFolder = demos, Language = "en" };
    L.Set("en");
    var tracker = new Tracker(store, config, new TrackerData());
    var isReady = typeof(Tracker).GetMethod("IsReady", BindingFlags.NonPublic | BindingFlags.Instance)!;
    bool Ready(FileInfo f, bool once = false) => (bool)isReady.Invoke(tracker, new object[] { f, once })!;
    FileInfo Fixture(string name, byte[] bytes, TimeSpan age)
    {
        var path = Path.Combine(demos, name + ".replay"); File.WriteAllBytes(path, bytes);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow - age); return new FileInfo(path);
    }
    Check("Fresh finalized zero-key replay remains pending, even --once", () =>
    {
        var f = Fixture("fresh", Header(new byte[32]), TimeSpan.FromSeconds(15));
        Assert(!Ready(f) && !Ready(f) && !Ready(f, true), "Missing key should wait for finalization");
    });
    Check("Old finalized zero-key replay is skipped with key explanation", () =>
    {
        var f = Fixture("old", Header(new byte[32]), TimeSpan.FromMinutes(2));
        Assert(Ready(f), "Old missing-key replay must not remain pending forever");
        var process = typeof(Tracker).GetMethod("Process", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var result = process.Invoke(tracker, new object[] { f })!;
        var skipped = (string?)result.GetType().GetProperty("Skipped")!.GetValue(result);
        Assert(skipped?.Contains("key", StringComparison.OrdinalIgnoreCase) == true, "Expected missing-key skip explanation");
        Assert(tracker.Data.ProcessedFiles[Tracker.FileKey(f)] == "missing-key", "Missing key must not be stored as padding error");
        Assert(tracker.UnprocessedFiles().All(x => x.Name != f.Name), "Skipped file should not retry forever");
        File.SetLastWriteTimeUtc(f.FullName, DateTime.UtcNow); f.Refresh();
        Assert(tracker.UnprocessedFiles().Any(x => x.Name == f.Name), "Updated file must be eligible again");
    });
    Check("Valid finalized replay is ready after stable quiet period", () =>
    {
        var f = Fixture("valid", Header(validKey), TimeSpan.FromSeconds(15));
        Assert(!Ready(f) && Ready(f), "Valid completed file should need two stable checks");
    });
    Check("Old live replay without key is skipped", () =>
    {
        var f = Fixture("abandoned", Header(new byte[32], live: true), TimeSpan.FromMinutes(11));
        Assert(Ready(f), "Abandoned recording should be processed as incomplete");
    });
    Check("Upgrade re-evaluates prior padding errors once and preserves explicit skips", () =>
    {
        var data = new TrackerData { AnalyzerVersion = 10 };
        data.ProcessedFiles["bad"] = "error: Padding is invalid and cannot be removed.";
        data.ProcessedFiles["skip"] = "skipped";
        var upgrade = new Tracker(store, config, data);
        upgrade.UpgradeIfNeeded();
        Assert(!data.ProcessedFiles.ContainsKey("bad"), "Old padding error was not reset");
        Assert(data.ProcessedFiles["skip"] == "skipped", "Explicit user skip must be preserved");
        data.ProcessedFiles["new"] = "missing-key"; upgrade.UpgradeIfNeeded();
        Assert(data.ProcessedFiles.ContainsKey("new"), "Repeated upgrade should not reset results");
    });
}
finally { Directory.Delete(testFolder, recursive: true); }

// The Japanese suite is discovered so this runner can also establish the key-validation baseline independently.
var translations = Assembly.GetExecutingAssembly().GetTypes().FirstOrDefault(t => t.Name == "Translations");
if (translations != null) Check("Translations", () => translations.GetMethod("Run")!.Invoke(null, null));
var japanese = Assembly.GetExecutingAssembly().GetTypes().FirstOrDefault(t => t.Name == "JapaneseRegression");
if (japanese != null) Check("Japanese localization", () => japanese.GetMethod("Run")!.Invoke(null, null));
var consoleWidth = Assembly.GetExecutingAssembly().GetTypes().FirstOrDefault(t => t.Name == "ConsoleWidthRegression");
if (consoleWidth != null) Check("Japanese console display width", () => consoleWidth.GetMethod("Run")!.Invoke(null, null));

var realIndex = Array.IndexOf(args, "--real-replays");
if (realIndex >= 0 && realIndex + 1 < args.Length)
foreach (var file in Directory.EnumerateFiles(args[realIndex + 1], "*.replay")
    .Where(file => ReplayHeaderProbe.IsLive(file) == false && ReplayHeaderProbe.KeyMissing(file)))
    Check($"Real replay missing key is rejected before events: {Path.GetFileName(file)}", () =>
    {
        // Only completed snapshots with missing keys are selected; running recordings are excluded.
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var ms = new MemoryStream(); fs.CopyTo(ms); var bytes = ms.ToArray();
        var reader = new ProbeReader();
        using var archive = new Unreal.Core.BinaryReader(bytes.AsMemory());
        try { reader.ReadReplayInfo(archive); throw new Exception("Real missing key accepted"); }
        catch (InvalidReplayEncryptionKeyException) { }
    });

var allIndex = Array.IndexOf(args, "--artifacts-all");
if (allIndex >= 0 && allIndex + 1 < args.Length)
    Check("Generate every page and console output, in every language", () => Artifacts.Run(args[allIndex + 1]));

var artifactIndex = Array.IndexOf(args, "--artifacts");
if (artifactIndex >= 0 && artifactIndex + 1 < args.Length)
    Check("Generate Japanese report and preview data", () =>
    {
        L.Set("ja");
        var artifacts = new Store(Path.GetFullPath(args[artifactIndex + 1]));
        var config = new Config { Language = "ja", UpdateMode = "off",
            ShowOverlay = false, DemosFolder = Path.Combine(artifacts.Folder, "Demos") };
        Directory.CreateDirectory(config.DemosFolder);
        var data = new TrackerData { AnalyzerVersion = ReplayAnalyzer.CurrentVersion };
        var match = new MatchRecord { PlayerName = "サンプルプレイヤー", EpicId = "preview-player", SessionId = "preview-match",
            MatchStartUtc = new DateTime(2026, 11, 8, 2, 0, 0, DateTimeKind.Utc), Placement = 3, TotalPlayers = 100,
            DurationSeconds = 1200, ChestsOpened = 18, AmmoBoxesOpened = 4, Eliminations = 5,
            Playlist = "Playlist_DefaultSolo", AnalyzerVersion = ReplayAnalyzer.CurrentVersion };
        match.Chests.Add(new ChestRecord { Kind = ChestKinds.Normal, TimeSeconds = 61, Blueprint = "Tiered_Chest" });
        match.Chests.Add(new ChestRecord { Kind = ChestKinds.Rare, TimeSeconds = 145, Destroyed = true, Blueprint = "RareChest" });
        match.TreasureFinds.Add(new TreasureFind { Item = "Feu d'artifice doré", SourceKind = ChestKinds.Rare,
            ObtainedAtSeconds = 145, SourceCertain = true, TimeExact = true, FromGoldenChest = true });
        data.Matches.Add(match);
        artifacts.SaveConfig(config); artifacts.SaveData(data);
        ReportWriter.WriteAll(artifacts, config, data);
        Assert(File.ReadAllText(artifacts.ReportPath).Contains("宝箱カウンター"), "Japanese artifact missing");
        // The page of the graphical interface too, as a file: its styles and script must survive a refactor byte for byte.
        var guiPage = GuiPage.Html("preview-token");
        File.WriteAllText(Path.Combine(artifacts.Folder, "gui.html"), guiPage);
        Assert(!guiPage.Contains("__TOKEN__") && !guiPage.Contains("__FONT__") && !guiPage.Contains("__PENCIL__"), "GUI page placeholders left");
    });
    Check("Report has the match filter and its per-match data", () =>
    {
        L.Set("fr");
        var data = new TrackerData { AnalyzerVersion = ReplayAnalyzer.CurrentVersion };
        for (var i = 0; i < 3; i++)
        {
            var m = new MatchRecord { PlayerName = "filter-player", SessionId = "filter-" + i,
                MatchStartUtc = new DateTime(2026, 11, 8 + i, 2, 0, 0, DateTimeKind.Utc),
                ChestsOpened = 10 + i, AnalyzerVersion = ReplayAnalyzer.CurrentVersion };
            m.TreasureFinds.Add(new TreasureFind { Item = "Feu d'artifice doré", SourceKind = ChestKinds.Rare });
            data.Matches.Add(m);
        }
        var html = ReportWriter.Report(new Config(), data, Array.Empty<Profile>());
        Assert(html.Contains("id=\"filters\"") && html.Contains("class=\"chip\" data-n=\"1\""), "filter chips missing");
        foreach (var n in new[] { "3", "5", "10", "20", "50", "0" })
            Assert(html.Contains("data-n=\"" + n + "\""), "filter chip " + n + " missing");
        var start = html.IndexOf("<script type=\"application/json\" id=\"cfdata\">", StringComparison.Ordinal);
        Assert(start >= 0, "filter data missing");
        start = html.IndexOf('>', start) + 1;
        var json = html[start..html.IndexOf("</script>", start, StringComparison.Ordinal)];
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert(root.GetProperty("rows").GetArrayLength() == 3, "filter data must hold one row per match");
        var row = root.GetProperty("rows")[0];
        Assert(row.GetArrayLength() == 6, "filter row must be chests, squad chests, treasures, team treasures, session, day");
        Assert(root.GetProperty("days").GetArrayLength() == 30, "filter data must hold the 30 days of the chart");
        Assert(root.GetProperty("text").GetProperty("chest").GetString() == "coffre", "filter texts must be translated");
        Assert(html.Contains("id=\"tcount-matches\"") && html.Contains("data-i=\"0\""), "filter row markers missing");
    });
// Statistics of the report: one class per section file (Stats, StatsPace, ...), each with a static Run().
foreach (var stats in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.Name.StartsWith("Stats") && t.GetMethod("Run") != null).OrderBy(t => t.Name))
    Check($"Statistics of the report ({stats.Name})", () => stats.GetMethod("Run")!.Invoke(null, null));
Check("Release notes: a What's new list in every language", () =>
{
    foreach (var code in L.Codes)
        Assert(ReleaseNotes.WhatsNew(ReleaseNotes.Embedded, code).Count >= 3, $"No What's new list for {code}");
    Assert(ReleaseNotes.WhatsNew(ReleaseNotes.Embedded, "ja")[0] != ReleaseNotes.WhatsNew(ReleaseNotes.Embedded, "en")[0], "Japanese notes fall back to English");
});
// The real app, as the window starts it: the page must receive a complete state (a state that cannot be built
// leaves the window empty, as when a shared field of Program was shadowed by a local in 1.6.0).
Check("Window state is complete (real app)", () =>
{
    var exe = Path.Combine(AppContext.BaseDirectory, "ChestCounter.exe");
    Assert(File.Exists(exe), "ChestCounter.exe not next to the tests");
    var root = Path.Combine(Path.GetTempPath(), "ChestCounterGuiState-" + Guid.NewGuid().ToString("N"));
    var urlFile = Path.Combine(root, "url.txt");
    Directory.CreateDirectory(Path.Combine(root, "demos"));
    var start = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var arg in new[] { "--lang", "en", "--data", Path.Combine(root, "data"), "--demos", Path.Combine(root, "demos") }) start.ArgumentList.Add(arg);
    start.Environment["CHESTCOUNTER_GUI_URL_FILE"] = urlFile;
    start.Environment["CHESTCOUNTER_CONTENT_URL"] = "http://127.0.0.1:9/none"; // no network in tests
    start.Environment["CHESTCOUNTER_UPDATE_API"] = "http://127.0.0.1:9/none";
    using var app = System.Diagnostics.Process.Start(start)!;
    app.OutputDataReceived += (_, _) => { };
    app.ErrorDataReceived += (_, _) => { };
    app.BeginOutputReadLine();
    app.BeginErrorReadLine();
    try
    {
        var until = DateTime.UtcNow.AddSeconds(60);
        while (!File.Exists(urlFile) && DateTime.UtcNow < until && !app.HasExited) Thread.Sleep(200);
        Assert(File.Exists(urlFile), app.HasExited ? $"the app exited ({app.ExitCode}) before serving the page" : "the app never served the page");
        var url = new Uri(File.ReadAllText(urlFile).Trim());
        var token = System.Web.HttpUtility.ParseQueryString(url.Query)["t"];
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(url, "/api/state"));
        request.Headers.Add("X-Token", token);
        using var response = http.Send(request);
        Assert(response.IsSuccessStatusCode, $"state request failed: {(int)response.StatusCode}");
        using var state = System.Text.Json.JsonDocument.Parse(response.Content.ReadAsStream());
        foreach (var field in new[] { "txt", "settings", "overlay", "paths", "version" })
            Assert(state.RootElement.TryGetProperty(field, out _), $"state has no \"{field}\"");
        Assert(state.RootElement.GetProperty("txt").EnumerateObject().Any(), "state has no texts");
    }
    finally
    {
        try { app.Kill(entireProcessTree: true); app.WaitForExit(10_000); } catch { }
        try { Directory.Delete(root, recursive: true); } catch { }
    }
});
Console.WriteLine($"{passed} passed, {failures.Count} failed");
return failures.Count == 0 ? 0 : 1;

sealed class ProbeReader : FortniteReplayReader.ReplayReader
{
    public ProbeReader() { Replay = new FortniteReplay { Info = new ReplayInfo(), Header = new ReplayHeader() }; }
    public void SetInfo(bool encrypted, byte[] key) { Replay.Info.IsEncrypted = encrypted; Replay.Info.EncryptionKey = key; }
    public FArchive Decrypt(FArchive input, int size) => DecryptBuffer(input, size);
}
