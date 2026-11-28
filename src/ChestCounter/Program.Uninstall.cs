using System.Diagnostics;
using ChestCounter;

/// <summary>Uninstall, and putting a text in the clipboard for it.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    static bool CopyToClipboard(string text)
    {
        try
        {
            // clip.exe reads UTF-16 with a byte order mark (any path, accents included).
            using var clip = Process.Start(new ProcessStartInfo("clip.exe") { RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true });
            if (clip == null)
            {
                return false;
            }
            var bytes = System.Text.Encoding.Unicode.GetPreamble().Concat(System.Text.Encoding.Unicode.GetBytes(text)).ToArray();
            clip.StandardInput.BaseStream.Write(bytes);
            clip.StandardInput.Close();
            return clip.WaitForExit(3000) && clip.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    // Uninstall: nothing left running, the exe deleted (and the data folder if asked). A running exe cannot delete itself:
    // a small hidden script waits for the counter to quit, deletes the files, then deletes itself.
    // Returns an error message, or null when the counter is about to quit.
    static string? UninstallNow(bool deleteData)
    {
        if (!OperatingSystem.IsWindows() || AppInfo.ExePath is not { } exe)
        {
            return "ChestCounter.exe";
        }
        // Nothing may start again: no entry at Windows logon, no standby (it would keep the exe in use).
        FortniteWatch.Apply(false, dataDir);
        config.StartWithFortnite = false;
        if (!deleteData)
        {
            try { store.SaveConfig(config); } catch { /* the folder is kept as it is */ }
        }

        var lines = new List<string>
        {
            "@echo off",
            "chcp 65001 >nul",
            // Wait for the counter (and the standby) to quit: deleting fails while the exe is in use.
            "for /l %%i in (1,1,60) do (",
            $"  del /f /q \"{exe}\" >nul 2>&1",
            $"  if not exist \"{exe}\" goto done",
            "  ping -n 2 127.0.0.1 >nul",
            ")",
            ":done",
            $"del /f /q \"{exe}.old\" >nul 2>&1",
        };
        if (deleteData)
        {
            lines.Add($"rmdir /s /q \"{Path.GetFullPath(store.Folder)}\" >nul 2>&1");
            // Native libraries unpacked by the single-file exe.
            lines.Add("rmdir /s /q \"%TEMP%\\.net\\ChestCounter\" >nul 2>&1");
        }
        lines.Add("(goto) 2>nul & del \"%~f0\"");
        try
        {
            var script = Path.Combine(Path.GetTempPath(), $"ChestCounter-uninstall-{Environment.ProcessId}.cmd");
            File.WriteAllText(script, string.Join("\r\n", lines) + "\r\n", new System.Text.UTF8Encoding(false));
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{script}\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() })?.Dispose();
        }
        catch (Exception ex)
        {
            return ex.Message;
        }

        uninstalled = true;
        quit = true;
        return null;
    }
}
