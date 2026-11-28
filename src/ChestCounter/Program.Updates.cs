using ChestCounter;

/// <summary>New versions: asked on GitHub, announced, downloaded and installed.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements): the state it shares is in Program.State.cs.</remarks>
partial class Program
{
    // Manual check: asks GitHub now (a version may have come out since the counter was opened).
    static void CheckForUpdate()
    {
        Console.WriteLine(L.T("Recherche d'une nouvelle version sur GitHub…", "Checking GitHub for a new version…", "Buscando una nueva versión en GitHub…", "GitHubで新しいバージョンを確認しています…"));
        var (found, reached) = Updater.CheckDetailedAsync().GetAwaiter().GetResult();
        if (found == null)
        {
            Console.WriteLine(reached
                ? L.T($"Tu as déjà la dernière version ({AppInfo.VersionText}).", $"You already have the latest version ({AppInfo.VersionText}).", $"Ya tienes la última versión ({AppInfo.VersionText}).", $"既に最新バージョン（{AppInfo.VersionText}）を使用しています。")
                : L.T("GitHub est injoignable pour l'instant (pas de connexion ?) : réessaie plus tard.",
                    "GitHub cannot be reached right now (no connection?): try again later.",
                    "No se puede acceder a GitHub ahora mismo (¿sin conexión?): inténtalo más tarde.", "現在GitHubに接続できません。ネットワーク接続を確認し、後でもう一度お試しください。"));
            return;
        }
        Volatile.Write(ref update, found);
        updateAnnounced = true;
    }

    static void InstallUpdate(UpdateInfo u)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(L.T($"Téléchargement de la version {u.Version.ToString(3)}…", $"Downloading version {u.Version.ToString(3)}…", $"Descargando la versión {u.Version.ToString(3)}…", $"バージョン {u.Version.ToString(3)} をダウンロードしています…"));
        Console.ResetColor();
        var error = Updater.Install(u);
        if (error != null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(L.T($"Mise à jour impossible : {error}", $"Update failed: {error}", $"No se pudo actualizar: {error}", $"更新に失敗しました: {error}"));
            Console.ResetColor();
            Console.WriteLine(L.T($"Tu peux la télécharger à la main : {u.PageUrl}", $"You can download it manually: {u.PageUrl}", $"Puedes descargarla a mano: {u.PageUrl}", $"手動でもダウンロードできます: {u.PageUrl}"));
            return;
        }
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(L.T("Mise à jour installée : redémarrage du compteur…", "Update installed: restarting the counter…", "Actualización instalada: reiniciando el contador…", "更新をインストールしました。カウンターを再起動しています…"));
        Console.ResetColor();
        restart = true;
        quit = true;
    }
}
