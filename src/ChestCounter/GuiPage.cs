namespace ChestCounter;

/// <summary>
/// The page of the graphical interface: one HTML file (styles and script inside), drawn by the script from the state
/// the counter sends (<see cref="GuiServer"/>). Texts come with the state, in the chosen language.
/// </summary>
public static class GuiPage
{
    /// <summary>Every text of the page, in the chosen language.</summary>
    public static Dictionary<string, string> Texts() => new()
    {
        ["home"] = L.S("gui.home"),
        ["report"] = L.S("gui.report"),
        ["overlay"] = L.S("gui.overlay"),
        ["settings"] = L.S("gui.settings"),
        ["help"] = L.S("gui.help"),
        ["total"] = L.S("gui.total"),
        ["totalSub"] = L.S("gui.totalSub"),
        ["byHand"] = L.S("gui.byHand"),
        ["session"] = L.S("gui.session"),
        ["last"] = L.S("gui.last"),
        ["squad"] = L.S("gui.squad"),
        ["squadSub"] = L.S("gui.squadSub"),
        ["inaccurate"] = L.S("gui.inaccurate"),
        ["inaccurateWhy"] = L.S("gui.inaccurateWhy"),
        ["treasures"] = L.S("gui.treasures"),
        ["matches"] = L.S("gui.matches"),
        ["perMatch"] = L.S("gui.perMatch"),
        ["openReport"] = L.S("gui.openReport"),
        ["showOverlay"] = L.S("gui.showOverlay"),
        ["hideOverlay"] = L.S("gui.hideOverlay"),
        ["lock"] = L.S("gui.lock"),
        ["unlock"] = L.S("gui.unlock"),
        ["activity"] = L.S("gui.activity"),
        ["noActivity"] = L.S("gui.noActivity"),
        ["analyzing"] = L.S("gui.analyzing"),
        ["whatsNew"] = L.S("gui.whatsNew"),
        ["newVersion"] = L.S("gui.newVersion"),
        ["install"] = L.S("gui.install"),
        ["checkUpdate"] = L.S("gui.checkUpdate"),
        ["welcome"] = L.S("gui.welcome"),
        ["welcomeText"] = L.S("gui.welcomeText"),
        ["ok"] = L.S("gui.ok"),
        ["moreInfo"] = L.S("gui.moreInfo"),
        ["wMin"] = L.S("gui.wMin"),
        ["wMax"] = L.S("gui.wMax"),
        ["wRestore"] = L.S("gui.wRestore"),
        ["wClose"] = L.S("gui.wClose"),
        ["keepOpen"] = L.S("gui.keepOpen"),
        ["autoCloseText"] = L.S("gui.autoCloseText"),
        ["welcomeQuick"] = L.S("gui.welcomeQuick"),
        ["welcomeDone"] = L.S("gui.welcomeDone"),
        ["inGame"] = L.S("gui.inGame"),
        ["inGameHelp"] = L.S("gui.inGameHelp"),
        ["style"] = L.S("gui.style"),
        ["hud"] = L.S("gui.hud"),
        ["classic"] = L.S("gui.classic"),
        ["size"] = L.S("gui.size"),
        ["opacity"] = L.S("gui.opacity"),
        ["squadToggle"] = L.S("gui.squadToggle"),
        ["squadHelp"] = L.S("gui.squadHelp"),
        ["obs"] = L.S("gui.obs"),
        ["obsSteps"] = L.S("gui.obsSteps"),
        ["copy"] = L.S("gui.copy"),
        ["copied"] = L.S("gui.copied"),
        ["preview"] = L.S("gui.preview"),
        ["language"] = L.S("gui.language"),
        ["times"] = L.S("gui.times"),
        ["timesHelp"] = L.S("gui.timesHelp"),
        ["timesLocal"] = L.S("gui.timesLocal"),
        ["timesUtc"] = L.S("gui.timesUtc"),
        ["clock"] = L.S("gui.clock"),
        ["clockAuto"] = L.S("gui.clockAuto"),
        ["clock12"] = L.S("gui.clock12"),
        ["clock24"] = L.S("gui.clock24"),
        ["h12"] = L.S("gui.h12"),
        ["h24"] = L.S("gui.h24"),
        ["tray"] = L.S("gui.tray"),
        ["trayHelp"] = L.S("gui.trayHelp"),
        ["footerWindow"] = L.S("gui.footerWindow"),
        ["withFortnite"] = L.S("gui.withFortnite"),
        ["withFortniteHelp"] = L.S("gui.withFortniteHelp"),
        ["updates"] = L.S("gui.updates"),
        ["upPrompt"] = L.S("gui.upPrompt"),
        ["upAuto"] = L.S("gui.upAuto"),
        ["upOff"] = L.S("gui.upOff"),
        ["profile"] = L.S("gui.profile"),
        ["demos"] = L.S("gui.demos"),
        ["demosMissing"] = L.S("gui.demosMissing"),
        ["save"] = L.S("gui.save"),
        ["cleanup"] = L.S("gui.cleanup"),
        ["cleanupHelp"] = L.S("gui.cleanupHelp"),
        ["cleanupConfirm"] = L.S("gui.cleanupConfirm"),
        ["keepReplays"] = L.S("gui.keepReplays"),
        ["reviewCleanup"] = L.S("gui.reviewCleanup"),
        ["reviewCleanupHelp"] = L.S("gui.reviewCleanupHelp"),
        ["reviewWarning"] = L.S("gui.reviewWarning"),
        ["reviewTotal"] = L.S("gui.reviewTotal"),
        ["reviewNone"] = L.S("gui.reviewNone"),
        ["reviewFreed"] = L.S("gui.reviewFreed"),
        ["reviewFailed"] = L.S("gui.reviewFailed"),
        ["deletePermanent"] = L.S("gui.deletePermanent"),
        ["deleteConfirm"] = L.S("gui.deleteConfirm"),
        ["protectedPaths"] = L.S("gui.protectedPaths"),
        ["protectedHelp"] = L.S("gui.protectedHelp"),
        ["protectedNone"] = L.S("gui.protectedNone"),
        ["protectedPlaceholder"] = L.S("gui.protectedPlaceholder"),
        ["protect"] = L.S("gui.protect"),
        ["unprotect"] = L.S("gui.unprotect"),
        ["protectedInvalid"] = L.S("gui.protectedInvalid"),
        ["editChests"] = L.S("gui.editChests"),
        ["close"] = L.S("gui.close"),
        ["manual"] = L.S("gui.manual"),
        ["manualHelp"] = L.S("gui.manualHelp"),
        ["manualTotal"] = L.S("gui.manualTotal"),
        ["addBtn"] = L.S("gui.addBtn"),
        ["removeEntry"] = L.S("gui.removeEntry"),
        ["thisWeek"] = L.S("gui.thisWeek"),
        ["thisWeekHelp"] = L.S("gui.thisWeekHelp"),
        ["estimate"] = L.S("gui.estimate"),
        ["estimateHelp"] = L.S("gui.estimateHelp"),
        ["career"] = L.S("gui.career"),
        ["compute"] = L.S("gui.compute"),
        ["add"] = L.S("gui.add"),
        ["estimateTooFew"] = L.S("gui.estimateTooFew"),
        ["estimateNothing"] = L.S("gui.estimateNothing"),
        ["dataFolder"] = L.S("gui.dataFolder"),
        ["errorLog"] = L.S("gui.errorLog"),
        ["issue"] = L.S("gui.issue"),
        ["project"] = L.S("gui.project"),
        ["helpText"] = L.S("gui.helpText"),
        ["uninstall"] = L.S("gui.uninstall"),
        ["keepData"] = L.S("gui.keepData"),
        ["deleteData"] = L.S("gui.deleteData"),
        ["uninstallConfirm"] = L.S("gui.uninstallConfirm"),
        ["quit"] = L.S("gui.quit"),
        ["quitConfirm"] = L.S("gui.quitConfirm"),
        ["closed"] = L.S("gui.closed"),
        ["offline"] = L.S("gui.offline"),
        ["footer"] = L.S("gui.footer"),
    };

    public static string Html(string token) => Template
        .Replace("__CSS__", WebFiles.GuiCss)
        .Replace("__JS__", WebFiles.GuiJs)
        .Replace("__TOKEN__", token)
        .Replace("__FONT__", ReportWriter.FontFaceCss)
        .Replace("__PENCIL__", ReportWriter.PencilIcon);

    private const string Template = """
        <!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
        <title>Chest Counter</title>
        <style>__FONT__
        __CSS__
        </style></head><body><div class="tbar"><div class="wctl">
          <button type="button" id="wmin"><svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><path d="M0 5.5h10" stroke="currentColor" stroke-width="1.1"/></svg></button>
          <button type="button" id="wmax"><svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><rect id="wmaxicon" x=".55" y=".55" width="8.9" height="8.9" fill="none" stroke="currentColor" stroke-width="1.1"/><path id="wresicon" d="M2.5 2.5V.55h6.95v6.95H7.5M.55 2.5h6.95v6.95H.55z" fill="none" stroke="currentColor" stroke-width="1.1" style="display:none"/></svg></button>
          <button type="button" id="wclose" class="x"><svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><path d="M.5.5l9 9M9.5.5l-9 9" stroke="currentColor" stroke-width="1.2"/></svg></button>
        </div></div><div id="scroll"><main><div id="app"><p class="note">…</p></div><section id="activityPane" class="hidden"><h2 class="pirate"></h2><div class="card log"></div></section><section id="reportPane" class="hidden"><iframe id="rep" title="Report" scrolling="no"></iframe></section><div id="foot"></div></main></div>
        <dialog id="dlg" aria-labelledby="dlgT"><div class="dhead"><h2 class="pirate" id="dlgT"></h2><button type="button" class="dclose" id="dlgX">×</button></div><div id="dlgB"></div></dialog>
        <script>
        __JS__
        </script></body></html>
        """;
}
