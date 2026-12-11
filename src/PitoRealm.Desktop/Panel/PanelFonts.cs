using System.Windows.Media;

namespace PitoRealm.Desktop.Panel;

public static class PanelFonts
{
    private static readonly string UserFontDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts");

    internal static string? LocalLexendFile { get; } =
        Directory.Exists(UserFontDirectory)
            ? Directory.EnumerateFiles(UserFontDirectory, "Lexend*.ttf").OrderBy(path =>
                Path.GetFileName(path).Equals("Lexend-Regular.ttf", StringComparison.OrdinalIgnoreCase) ? 0 : 1).FirstOrDefault()
            : null;

    // Windows can have the font files in the user's font directory without advertising them
    // through WPF's system collection. Resolve that folder directly when the files are present.
    public static FontFamily Lexend { get; } = LocalLexendFile is not null
        ? new FontFamily(new Uri(UserFontDirectory + Path.DirectorySeparatorChar), "./#Lexend")
        : new FontFamily("Lexend, Segoe UI");
}
