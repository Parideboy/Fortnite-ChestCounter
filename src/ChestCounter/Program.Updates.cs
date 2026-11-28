using ChestCounter;

/// <summary>New versions: asked on GitHub, announced, downloaded and installed.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    // Manual check: asks GitHub now (a version may have come out since the counter was opened).
    static void CheckForUpdate()
    {
        Console.WriteLine(L.S("program.checking_github_for_a_new_version"));
        var (found, reached) = Updater.CheckDetailedAsync().GetAwaiter().GetResult();
        if (found == null)
        {
            Console.WriteLine(reached
                ? L.F("program.you_already_have_the_latest_version", AppInfo.VersionText)
                : L.S("program.github_cannot_be_reached_right_now"));
            return;
        }
        Volatile.Write(ref update, found);
        updateAnnounced = true;
    }

    static void InstallUpdate(UpdateInfo u)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(L.F("program.downloading_version", u.Version.ToString(3)));
        Console.ResetColor();
        var error = Updater.Install(u);
        if (error != null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(L.F("program.update_failed", error));
            Console.ResetColor();
            Console.WriteLine(L.F("program.you_can_download_it_manually", u.PageUrl));
            return;
        }
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(L.S("program.update_installed_restarting_the_counter"));
        Console.ResetColor();
        restart = true;
        quit = true;
    }
}
