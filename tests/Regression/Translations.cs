using System.Text.RegularExpressions;
using ChestCounter;

/// <summary>
/// Checks the keyed translation files (Lang/*.json, embedded in the exe): the same keys in French, English and Spanish,
/// every key the code asks for in en.json and every en.json key used, the same placeholders in every language.
/// Japanese may be incomplete (its missing keys are listed, they are not a failure) but its placeholders must match.
/// </summary>
public static class Translations
{
    private static readonly string[] Complete = { "fr", "en", "es" };

    public static void Run()
    {
        var en = Load("en.json");
        foreach (var code in Complete)
        {
            var texts = Load(code + ".json");
            var missing = en.Keys.Except(texts.Keys).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var extra = texts.Keys.Except(en.Keys).OrderBy(k => k, StringComparer.Ordinal).ToList();
            if (missing.Count > 0) throw new Exception($"{code}.json lacks {missing.Count} keys: {string.Join(", ", missing.Take(10))}");
            if (extra.Count > 0) throw new Exception($"{code}.json has {extra.Count} keys English does not: {string.Join(", ", extra.Take(10))}");
        }
        foreach (var code in Complete)
        {
            var texts = Load(code + ".json");
            foreach (var key in texts.Keys.Where(k => k.EndsWith(".one", StringComparison.Ordinal)))
            {
                var other = key[..^".one".Length] + ".other";
                if (!texts.ContainsKey(other)) throw new Exception($"{code}.json: {key} has no {other}");
            }
            foreach (var key in texts.Keys.Where(k => k.EndsWith(".other", StringComparison.Ordinal)))
            {
                var one = key[..^".other".Length] + ".one";
                if (!texts.ContainsKey(one)) throw new Exception($"{code}.json: {key} has no {one}");
            }
        }

        var used = UsedKeys();
        var unknown = used.Where(k => !en.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (unknown.Count > 0) throw new Exception($"{unknown.Count} keys asked for by the code are not in en.json: {string.Join(", ", unknown.Take(10))}");
        var unused = en.Keys.Where(k => !used.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (unused.Count > 0) throw new Exception($"{unused.Count} keys of en.json are not used by the code: {string.Join(", ", unused.Take(10))}");

        foreach (var code in Complete.Append("ja"))
        {
            var texts = Load(code + ".json");
            foreach (var (key, text) in texts)
            {
                if (!en.TryGetValue(key, out var english)) continue;
                var expected = Placeholders(english);
                var found = Placeholders(text);
                if (!expected.SetEquals(found))
                    throw new Exception($"{code}.json: {key} uses {Show(found)}, English uses {Show(expected)}");
            }
        }

        var japanese = Load("ja.json");
        var gaps = en.Keys.Where(k => !japanese.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (gaps.Count > 0)
        {
            Console.WriteLine($"     Japanese: {gaps.Count} of {en.Count} texts missing (fallback to English): {string.Join(", ", gaps)}");
        }
    }

    /// <summary>Placeholder numbers of a text ("{0}", "{1:F2}"; "{{" and "}}" are literal braces).</summary>
    private static HashSet<int> Placeholders(string text)
    {
        var found = new HashSet<int>();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '{' && i + 1 < text.Length && text[i + 1] == '{') { i++; continue; }
            if (text[i] == '}' && i + 1 < text.Length && text[i + 1] == '}') { i++; continue; }
            if (text[i] != '{') continue;
            var j = i + 1;
            while (j < text.Length && char.IsAsciiDigit(text[j])) j++;
            if (j > i + 1 && j < text.Length && (text[j] == '}' || text[j] == ':' || text[j] == ','))
                found.Add(int.Parse(text[(i + 1)..j]));
        }
        return found;
    }

    private static string Show(HashSet<int> set) => set.Count == 0 ? "no placeholder" : string.Join(", ", set.OrderBy(i => i).Select(i => "{" + i + "}"));

    private static Dictionary<string, string> Load(string name)
    {
        using var stream = typeof(L).Assembly.GetManifestResourceStream(name) ?? throw new Exception("Missing embedded " + name);
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }

    /// <summary>Keys of the texts the code asks for: L.S("key"), L.F("key", ...), L.C(n, "key") (.one / .other).</summary>
    private static HashSet<string> UsedKeys()
    {
        var folder = Path.Combine(RepoRoot(), "src", "ChestCounter");
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs"))
        {
            var code = File.ReadAllText(file);
            // Only the code: the examples of the documentation are not keys the counter asks for.
            code = string.Join("\n", code.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)
                && !line.TrimStart().StartsWith("*", StringComparison.Ordinal)));
            foreach (Match m in Regex.Matches(code, "L\\.(?:S|F)\\(\"([^\"]+)\""))
                used.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(code, "L\\.C\\(.+?, \"([^\"]+)\"\\)"))
            {
                used.Add(m.Groups[1].Value + ".one");
                used.Add(m.Groups[1].Value + ".other");
            }
        }
        return used;
    }

    /// <summary>The folder of the solution (it holds src/ChestCounter/Lang), found from the test binary.</summary>
    private static string RepoRoot()
    {
        for (var folder = AppContext.BaseDirectory; folder != null; folder = Path.GetDirectoryName(folder))
        {
            if (Directory.Exists(Path.Combine(folder, "src", "ChestCounter", "Lang"))) return folder;
        }
        throw new Exception("repository root not found from " + AppContext.BaseDirectory);
    }
}
