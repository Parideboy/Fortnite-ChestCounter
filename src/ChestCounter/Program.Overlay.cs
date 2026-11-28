using ChestCounter;

/// <summary>The overlay on screen: start, show or hide, new appearance, new figures.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    static void StartOverlay()
    {
        if (!OperatingSystem.IsWindows() || NativeOverlay.IsRunning)
        {
            return;
        }
        NativeOverlay.SetAppearance(config.OverlaySize, config.OverlayOpacity);
        if (Array.IndexOf(NativeOverlay.Styles, config.OverlayStyle) < 0)
        {
            config.OverlayStyle = "hud"; // a style tried in a test version and removed since
        }
        NativeOverlay.SetStyle(config.OverlayStyle);
        NativeOverlay.Start(config.OverlayX, config.OverlayY, config.OverlayLocked,
            (x, y) =>
            {
                config.OverlayX = x;
                config.OverlayY = y;
                try { store.SaveConfig(config); } catch { /* ignore */ }
            },
            locked =>
            {
                config.OverlayLocked = locked;
                try { store.SaveConfig(config); } catch { /* ignore */ }
            });
        UpdateOverlay(store, config, data, tracker.LiveMatch, tracker.IsLive);
    }

    static void ToggleOverlay()
    {
        config.ShowOverlay = !config.ShowOverlay;
        if (config.ShowOverlay)
        {
            StartOverlay();
        }
        else if (OperatingSystem.IsWindows())
        {
            NativeOverlay.Stop();
        }
    }

    // Shows the new size / opacity on the overlay right away.
    static void ApplyOverlayAppearance()
    {
        if (OperatingSystem.IsWindows() && NativeOverlay.IsRunning)
        {
            NativeOverlay.SetAppearance(config.OverlaySize, config.OverlayOpacity);
        }
    }

    static void UpdateOverlay(Store store, Config config, TrackerData d, MatchRecord? live, bool inProgress)
    {
        ReportWriter.OverlayStyle = config.OverlayStyle;
        var view = OverlayModel.Build(Profiles.View(d, config), live, inProgress, config.ShowSquadTotal);
        ReportWriter.WriteOverlay(store, view);
        if (OperatingSystem.IsWindows() && NativeOverlay.IsRunning)
        {
            NativeOverlay.Update(view);
        }
    }
}
