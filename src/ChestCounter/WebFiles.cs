using System.Text;

namespace ChestCounter;

/// <summary>
/// Styles and scripts of the pages, kept as real files (<c>Web/*.css</c>, <c>Web/*.js</c>, embedded in the exe by
/// ChestCounter.csproj) instead of C# string literals: written and edited like the CSS and JavaScript they are.
/// Read once, at the first use of a page.
/// </summary>
internal static class WebFiles
{
    /// <summary>Styles of the report and of the windows of the graphical interface.</summary>
    public static readonly string ReportCss = Read("report.css");
    public static readonly string GuiCss = Read("gui.css");

    /// <summary>Scripts of the report (folded tables, obtained treasures) and of the window.</summary>
    public static readonly string ReportJs = Read("report.js");
    public static readonly string GuiJs = Read("gui.js");

    private static string Read(string name)
    {
        using var stream = typeof(WebFiles).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing embedded page file: " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var text = reader.ReadToEnd();
        // The C# literals these files replace ended without a line break, and used the Windows one (the pages are
        // written for Windows, whatever the line breaks of the folder they were checked out in).
        text = text.TrimEnd('\r', '\n');
        return text.Replace("\r\n", "\n").Replace("\n", "\r\n");
    }
}
