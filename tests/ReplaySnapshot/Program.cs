using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ChestCounter;

// Regression guard for the analyzer, run against real replays that cannot be committed (they contain
// player names). The summary of each replay is stored next to them (<folder>/chestcounter-snapshot.json)
// and compared on later runs. Replays missing from the snapshot are reported as new, not as failures.

const string Usage = "usage: ReplaySnapshot [--replays <folder>] [--snapshot <file>] [--update]";
var timeout = TimeSpan.FromMinutes(3); // same per-file limit as Tracker.ParseTimeout

string? folder = null, snapshotPath = null;
var update = false;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--replays" when i + 1 < args.Length: folder = args[++i]; break;
        case "--snapshot" when i + 1 < args.Length: snapshotPath = args[++i]; break;
        case "--update": update = true; break;
        default:
            Console.Error.WriteLine($"unknown argument: {args[i]}");
            Console.Error.WriteLine(Usage);
            return 2;
    }
}

folder ??= Environment.GetEnvironmentVariable("CHESTCOUNTER_REPLAYS");
if (string.IsNullOrWhiteSpace(folder))
{
    Console.WriteLine("No replay folder: pass --replays or set CHESTCOUNTER_REPLAYS (replay snapshot check skipped).");
    return 0;
}
if (!Directory.Exists(folder))
{
    Console.Error.WriteLine($"replay folder not found: {folder}");
    return 2;
}
snapshotPath ??= Path.Combine(folder, "chestcounter-snapshot.json");

var files = Directory.EnumerateFiles(folder, "*.replay")
    .Select(p => new FileInfo(p))
    .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
    .ToList();
if (files.Count == 0)
{
    Console.WriteLine($"no *.replay in {folder} (nothing to check).");
    return 0;
}

var clock = Stopwatch.StartNew();
var fresh = new JsonObject();
for (var i = 0; i < files.Count; i++)
{
    var fileClock = Stopwatch.StartNew();
    var summary = Summarize(files[i]);
    fresh[files[i].Name] = summary;
    var state = summary["error"] is { } error ? $"ERROR {error}" : $"{summary["chests"]} chests";
    Console.WriteLine($"[{i + 1}/{files.Count}] {files[i].Name}: {state} ({fileClock.Elapsed.TotalSeconds:0.0}s)");
}
clock.Stop();

var stored = Load(snapshotPath);
if (stored == null || update)
{
    var document = new JsonObject { ["version"] = 1, ["replays"] = fresh };
    File.WriteAllText(snapshotPath, document.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine($"{(update ? "updated" : "created")} {snapshotPath} with {files.Count} replays in {clock.Elapsed.TotalSeconds:0.0}s.");
    return 0;
}

var differences = 0;
var added = 0;
var matched = 0;
foreach (var (name, summary) in fresh)
{
    if (stored[name] is not { } before)
    {
        added++;
        Console.WriteLine($"NEW   {name}");
        continue;
    }
    var diff = Diff(before, summary!);
    if (diff.Count == 0)
    {
        matched++;
        continue;
    }
    differences++;
    Console.WriteLine($"DIFF  {name}");
    foreach (var line in diff) Console.WriteLine("  " + line);
}

if (differences == 0)
{
    Console.WriteLine($"{matched} replays match {snapshotPath} ({added} new), checked in {clock.Elapsed.TotalSeconds:0.0}s.");
    return 0;
}
Console.WriteLine($"{differences} of {files.Count} replays differ from {snapshotPath}; rerun with --update after checking the change.");
return 1;

// ---- helpers ---------------------------------------------------------------------------------

JsonObject Summarize(FileInfo file)
{
    byte[] bytes;
    using (var fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
    {
        bytes = new byte[fs.Length];
        fs.ReadExactly(bytes);
    }

    MatchRecord? record = null;
    Exception? failure = null;
    var worker = new Thread(() =>
    {
        try
        {
            using var ms = new MemoryStream(bytes, writable: false);
            // Same entry point as Tracker.Analyze: the replay owner is the tracked player.
            record = new ReplayAnalyzer().Analyze(ms, file.Name, "");
        }
        catch (Exception e)
        {
            failure = e;
        }
    })
    {
        IsBackground = true,
        Priority = ThreadPriority.Lowest,
        Name = "ReplaySnapshot",
    };
    worker.Start();
    if (!worker.Join(timeout)) return new JsonObject { ["error"] = $"timeout after {timeout.TotalSeconds:0}s" };
    if (failure != null) return new JsonObject { ["error"] = $"{failure.GetType().Name}: {failure.Message}" };
    if (record == null) return new JsonObject { ["error"] = "no record" };

    var kinds = new JsonObject();
    foreach (var group in record.Chests.GroupBy(c => c.Kind).OrderBy(g => g.Key, StringComparer.Ordinal))
    {
        kinds[group.Key] = group.Count();
    }

    var treasures = new JsonArray();
    foreach (var treasure in record.TreasureFinds)
    {
        var source = treasure.SourceKind + (treasure.SourceDestroyed ? " (destroyed)" : "");
        treasures.Add(new JsonObject
        {
            ["name"] = treasure.PrizeId ?? treasure.Item,
            ["source"] = source,
            ["time"] = treasure.ObtainedAtSeconds is { } seconds ? Math.Round(seconds, 1) : null,
        });
    }

    return new JsonObject
    {
        ["analysis"] = "ok",
        ["analyzerVersion"] = record.AnalyzerVersion,
        ["chests"] = record.ChestsOpened,
        ["chestsByKind"] = kinds,
        ["destroyed"] = record.Chests.Count(c => c.Destroyed),
        ["ammoBoxes"] = record.AmmoBoxesOpened,
        ["teamChests"] = record.TeamChestsOpened,
        ["placement"] = record.Placement,
        ["treasures"] = treasures,
    };
}

JsonObject? Load(string path)
{
    if (!File.Exists(path)) return null;
    try
    {
        return JsonNode.Parse(File.ReadAllText(path))?["replays"] as JsonObject;
    }
    catch (JsonException e)
    {
        Console.Error.WriteLine($"cannot read {path}: {e.Message}");
        Environment.Exit(2);
        return null;
    }
}

// Field-level diff of two replay summaries, in the order the fields were written.
List<string> Diff(JsonNode before, JsonNode after)
{
    var lines = new List<string>();
    var beforeObject = before.AsObject();
    var afterObject = after.AsObject();
    var keys = beforeObject.Select(p => p.Key).Concat(afterObject.Select(p => p.Key)).Distinct();
    foreach (var key in keys)
    {
        var old = beforeObject[key];
        var fresh = afterObject[key];
        var oldText = old?.ToJsonString() ?? "null";
        var newText = fresh?.ToJsonString() ?? "null";
        if (oldText != newText) lines.Add($"{key}: {oldText} -> {newText}");
    }
    return lines;
}
