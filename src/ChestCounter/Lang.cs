using System.Globalization;
using System.Text.Json;

namespace ChestCounter;

/// <summary>
/// User interface language (French, English, Spanish or Japanese), chosen on first launch and saved in config.json.
/// Texts are keyed: the code asks for a key (<c>L.S("report.title")</c>, <c>L.F("report.count", n)</c>,
/// <c>L.C(n, "report.chests")</c>) and the text of every language lives in <c>Lang/{fr,en,es,ja}.json</c>, one flat
/// object of key -> text embedded in the exe and loaded once. Adding a language or rewording one is then a change to its
/// own file, and a text missing from a language falls back to English. <see cref="T"/> and <see cref="Count"/> remain for
/// the texts that are not literals in the code (built from data, or by the tests). Names stored in data.json (chest kinds,
/// treasure items) are kept in French for compatibility and translated when displayed (<see cref="Name"/>).
/// </summary>
public static class L
{
    /// <summary>Languages offered, in menu order.</summary>
    public static readonly string[] Codes = { "fr", "en", "es", "ja" };

    /// <summary>"fr", "en", "es" or "ja".</summary>
    public static string Code { get; private set; } = "fr";

    public static bool En => Code == "en";
    public static bool Es => Code == "es";
    public static bool Ja => Code == "ja";

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("fr-FR");

    public static void Set(string? code)
    {
        Code = Normalize(code) ?? "fr";
        Culture = CultureInfo.GetCultureInfo(T("fr-FR", "en-GB", "es-ES", "ja-JP"));
    }

    /// <summary>"fr", "en", "es", "ja" or null when the answer is not recognized.</summary>
    public static string? Normalize(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "fr" or "fra" or "fre" or "french" or "français" or "francais" or "francés" or "frances" => "fr",
        "en" or "eng" or "english" or "anglais" or "inglés" or "ingles" => "en",
        "es" or "spa" or "spanish" or "español" or "espanol" or "espagnol" => "es",
        "ja" or "jpn" or "japanese" or "日本語" or "ja-jp" => "ja",
        _ => null,
    };

    /// <summary>Name of a language in that language (menus).</summary>
    public static string NativeName(string code) => code switch { "en" => "English", "es" => "Español", "ja" => "日本語", _ => "Français" };

    /// <summary>Language of Windows when it is one of ours, English otherwise.</summary>
    public static string SystemDefault => Normalize(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? "en";

    // ---- Texts of the interface, by key (Lang/*.json) --------------------------------------------------

    /// <summary>Every text of every language: key -> text, from the JSON files embedded in the exe.</summary>
    private static readonly Dictionary<string, Dictionary<string, string>> Translations = new()
    {
        ["fr"] = ReadTexts("fr.json"),
        ["en"] = ReadTexts("en.json"),
        ["es"] = ReadTexts("es.json"),
        ["ja"] = ReadTexts("ja.json"),
    };

    private static Dictionary<string, string> ReadTexts(string name)
    {
        using var stream = typeof(L).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing translation file: " + name);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }

    /// <summary>Text of a key in the chosen language, else in English, else the key itself.</summary>
    public static string S(string key) =>
        Translations[Code].TryGetValue(key, out var text) ? text : Translations["en"].TryGetValue(key, out var english) ? english : key;

    /// <summary>
    /// Text of a key with its placeholders filled in ("{0}", "{1}", format specifiers and alignments kept). Formatted
    /// with the PC's culture, like the interpolated strings it replaces: the figures of a text do not depend on the
    /// language chosen for the interface.
    /// </summary>
    public static string F(string key, params object?[] args) => string.Format(CultureInfo.CurrentCulture, S(key), args);

    /// <summary>
    /// "3 coffres" / "3 chests" / "3 cofres" / "3 宝箱". French: singular for 0 and 1. English and Spanish: singular for
    /// 1 only. Japanese has a single form: its ".one" text, else English.
    /// </summary>
    public static string C(int n, string key)
    {
        var one = key + ".one";
        var other = key + ".other";
        var singular = n == 1 || !En && !Es && !Ja && n == 0; // French: 0 is singular too
        var text = Ja && Translations["ja"].TryGetValue(one, out var japanese) ? japanese : S(singular ? one : other);
        return $"{N(n)} {text}";
    }

    public static string T(string fr, string en, string es, string? ja = null) => Code switch { "en" => en, "es" => es, "ja" => ja ?? en, _ => fr };

    public static string N(int n) => n.ToString("N0", Culture);

    /// <summary>"3 coffres" / "3 chests" / "3 cofres" (regular plurals: + "s"), for texts that are not literals in the code.</summary>
    public static string Count(int n, string fr, string en, string es, string? ja = null) => Count(n, fr, fr + "s", en, en + "s", es, es + "s", ja);

    /// <summary>French: singular for 0 and 1. English and Spanish: singular for 1 only.</summary>
    public static string Count(int n, string frOne, string frMany, string enOne, string enMany, string esOne, string esMany, string? ja = null) => Code switch
    {
        "en" => $"{N(n)} {(n == 1 ? enOne : enMany)}",
        "es" => $"{N(n)} {(n == 1 ? esOne : esMany)}",
        "ja" => $"{N(n)} {ja ?? (n == 1 ? enOne : enMany)}",
        _ => $"{N(n)} {(n > 1 ? frMany : frOne)}",
    };

    /// <summary>"12e" / "12th" / "12.º".</summary>
    public static string Ordinal(int n)
    {
        if (Ja) return $"{n}位";
        if (Es)
        {
            return $"{n}.º";
        }
        if (!En)
        {
            return n == 1 ? "1er" : $"{n}e";
        }
        var suffix = (n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return $"{n}{suffix}";
    }

    // ---- Times shown to the player (Settings): local time or UTC, 12- or 24-hour clock ------------------

    /// <summary>Show times in UTC instead of the PC's time zone.</summary>
    public static bool UtcTimes { get; set; }

    /// <summary>"auto" (the Windows setting), "12" or "24".</summary>
    public static string ClockFormat { get; set; } = "auto";

    /// <summary>The Windows setting: 24-hour unless the short time pattern has an "h" (12-hour) in it.</summary>
    public static bool WindowsClock24 => !CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('h');

    public static bool Clock24 => ClockFormat switch { "12" => false, "24" => true, _ => WindowsClock24 };

    /// <summary>A UTC moment as it is shown: in UTC or in the PC's time zone.</summary>
    public static DateTime Shown(DateTime utc)
    {
        var u = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return UtcTimes ? u : u.ToLocalTime();
    }

    /// <summary>" UTC" after a time shown in UTC, nothing in local time.</summary>
    public static string Zone => UtcTimes ? " UTC" : "";

    /// <summary>The .NET pattern of a time of day ("HH:mm" / "h:mm tt"), with seconds or not.</summary>
    public static string TimePattern(bool seconds = false) => Clock24 ? (seconds ? "HH:mm:ss" : "HH:mm") : (seconds ? "h:mm:ss tt" : "h:mm tt");

    /// <summary>A time of day of a moment already converted by <see cref="Shown"/> ("22:54" / "10:54 PM", + " UTC").</summary>
    public static string Clock(DateTime shown, bool seconds = false) => shown.ToString(TimePattern(seconds), Culture) + Zone;

    /// <summary>Time stamp of the activity log, now ("[22:54:07]").</summary>
    public static string Stamp => $"[{Clock(Shown(DateTime.UtcNow), seconds: true)}]";

    /// <summary>The PC's time zone as an offset from UTC ("UTC−8", "UTC+5:30").</summary>
    public static string LocalOffset
    {
        get
        {
            var o = TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
            var sign = o < TimeSpan.Zero ? "−" : "+";
            o = o.Duration();
            return o == TimeSpan.Zero ? "UTC" : $"UTC{sign}{o.Hours}{(o.Minutes != 0 ? $":{o.Minutes:00}" : "")}";
        }
    }

    /// <summary>Short date + time of a match ("05/11 22:54" / "5 Nov 10:54 PM"), of a moment already converted by <see cref="Shown"/>.</summary>
    public static string DateTimeShort(DateTime shown) => shown.ToString((Ja ? "M月d日 " : En ? "d MMM " : "dd/MM ") + TimePattern(), Culture) + Zone;

    // French names stored in data.json -> English / Spanish / Japanese display names.
    private static readonly Dictionary<string, (string En, string Es, string? Ja)> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Coffre"] = ("Chest", "Cofre", "宝箱"),
        ["Coffre rare"] = ("Rare chest", "Cofre raro", "レア宝箱"),
        ["Coffre enterré"] = ("Buried chest", "Cofre enterrado", "埋められた宝箱"),
        ["Coffre d'esprit (rare)"] = ("Sprite chest (rare)", "Cofre de espíritu (raro)", null),
        ["Coffre des affiches d'esprit"] = ("Sprite poster chest", "Cofre de los carteles de espíritu", "精霊ポスターの宝箱"),
        ["Autre coffre"] = ("Other chest", "Otro cofre", "その他の宝箱"),
        ["Canon à butin"] = ("Loot cannon", "Cañón de botín", "戦利品キャノン"),
        ["Caisse de munitions"] = ("Ammo box", "Caja de munición", "弾薬箱"),
        ["Caisse de nourriture"] = ("Food box", "Caja de comida", "食料箱"),
        ["Autre conteneur"] = ("Other container", "Otro contenedor", "その他のコンテナ"),
        ["Trésor"] = ("Treasure", "Tesoro", "お宝"),
        ["Trésor (type inconnu)"] = ("Treasure (unknown type)", "Tesoro (tipo desconocido)", "お宝アイテム（種類不明）"),
        ["Feu d'artifice doré"] = ("Golden firework", "Fuego artificial dorado", "金色の花火"),
        ["Extracteur portable"] = ("Portable extractor", "Extractor portátil", "携帯型エクストラクター"),
        ["Localisateur d'esprit"] = ("Sprite locator", "Localizador de espíritus", "精霊ロケーター"),
        ["Localisateur chanceux"] = ("Lucky locator", "Localizador de la suerte", "ラッキーロケーター"),
        ["Accélérateur d'extraction"] = ("Extraction accelerator", "Acelerador de extracción", "採掘アクセラレーター"),
        ["inconnu"] = ("unknown", "desconocido", "不明"),
    };

    /// <summary>Display name of a chest kind or treasure item stored in French.</summary>
    public static string Name(string? stored)
    {
        if (stored != null)
        {
            stored = ChestKinds.Canonical(stored); // older name of a kind
            stored = TreasureNames.Canonical(stored);
        }
        if (string.IsNullOrEmpty(stored) || Code == "fr" || !Names.TryGetValue(stored, out var t))
        {
            return stored ?? "";
        }
        return Ja ? t.Ja ?? t.En : En ? t.En : t.Es;
    }
}
