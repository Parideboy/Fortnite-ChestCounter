using ChestCounter;

public static class JapaneseRegression
{
    public static void Run()
    {
        var previous = L.Code;
        try
        {
            foreach (var alias in new[] { "ja", "jpn", "japanese", "日本語", "ja-JP" })
                Equal("ja", L.Normalize(alias), "Japanese language alias");
            L.Set("ja");
            Equal("ja", L.Code, "Japanese language persists");
            Equal("ja-JP", L.Culture.Name, "Japanese culture");
            Equal("日本語", L.NativeName("ja"), "Japanese menu name");
            Equal("日本語", L.T("fr", "en", "es", "日本語"), "Japanese translation");
            Equal("en", L.T("fr", "en", "es"), "Missing translation falls back to English");
            Equal("3 宝箱", L.Count(3, "coffre", "chest", "cofre", "宝箱"), "Japanese count");
            Equal("3 試合", L.Count(3, "partie", "parties", "match", "matches", "partida", "partidas", "試合"), "Japanese irregular count");
            Equal("12位", L.Ordinal(12), "Japanese placement");
            L.ClockFormat = "24"; // upstream added a 12/24-hour setting; "auto" follows Windows
            Equal("11月8日 09:05", L.DateTimeShort(new DateTime(2026, 11, 8, 9, 5, 0)), "Japanese short date");
            Equal("宝箱", L.Name("Coffre"), "Persisted French chest name is translated");
            Equal("Coffre", ChestKinds.Normal, "Persisted chest kind is unchanged");
            Equal("custom name", L.Name("custom name"), "Custom names remain intact");
            Equal("金色の花火", L.Name("Feu d'artifice doré"), "Persisted treasure name is translated");
            var view = OverlayModel.Build(new TrackerData(), null, false);
            Equal("前の試合", view.CurrentCaption, "Japanese overlay caption");
            if (!ReportWriter.Overlay(view).Contains("宝箱オーバーレイ"))
                throw new Exception("Japanese overlay title missing");
            if (!ReportWriter.Csv(new TrackerData()).StartsWith("日時;モード;プレイヤー;"))
                throw new Exception("Japanese CSV headings missing");
            var html = ReportWriter.Report(new Config(), new TrackerData(), Array.Empty<Profile>());
            if (!html.Contains("lang=\"ja\"") || !html.Contains("宝箱カウンター"))
                throw new Exception("Japanese report language and title missing");
            var folder = Path.Combine(Path.GetTempPath(), "JapaneseRegression-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new Store(folder);
                store.SaveConfig(new Config { Language = L.Code });
                Equal("ja", store.LoadConfig()?.Language, "Japanese config round trip");
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
            L.Set("fr");
            Equal("2 coffres", L.Count(2, "coffre", "chest", "cofre"), "Existing French plural");
            L.Set("en");
            Equal("21st", L.Ordinal(21), "Existing English ordinal");
            L.Set("es");
            Equal("12.º", L.Ordinal(12), "Existing Spanish ordinal");
        }
        finally { L.Set(previous); }
    }

    private static void Equal(string? expected, string? actual, string scenario)
    {
        if (expected != actual) throw new Exception($"{scenario}: expected {expected}, got {actual}");
    }

}
