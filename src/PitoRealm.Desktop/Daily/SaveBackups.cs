using System.Globalization;
using System.Text.RegularExpressions;

namespace PitoRealm.Desktop.Daily;

/// <summary>
/// Daily copies of the save in backups\daily beside it, named city-2026-12-14.db. Only files with that exact
/// pattern are ever removed, so copies the player made by hand elsewhere in the backups folder stay untouched.
/// </summary>
internal static partial class SaveBackups
{
    public const int Keep = 7;

    public static string FolderFor(string databasePath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, "backups", "daily");

    public static string PathFor(string databasePath, DateOnly day) => Path.Combine(FolderFor(databasePath),
        $"{Path.GetFileNameWithoutExtension(databasePath)}-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.db");

    /// <summary>Backups of this save, newest day first.</summary>
    public static IReadOnlyList<(DateOnly Day, string Path)> List(string databasePath)
    {
        string folder = FolderFor(databasePath);
        if (!Directory.Exists(folder))
            return [];
        string stem = Path.GetFileNameWithoutExtension(databasePath);
        var backups = new List<(DateOnly, string)>();
        foreach (string file in Directory.EnumerateFiles(folder, stem + "-*.db"))
        {
            Match match = DayPattern().Match(Path.GetFileName(file));
            if (match.Success && string.Equals(match.Groups["stem"].Value, stem, StringComparison.OrdinalIgnoreCase) &&
                DateOnly.TryParseExact(match.Groups["day"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateOnly day))
                backups.Add((day, file));
        }
        return backups.OrderByDescending(backup => backup.Item1).ToList();
    }

    public static bool IsDue(string databasePath, DateOnly today) => !File.Exists(PathFor(databasePath, today));

    /// <summary>Writes today's copy, replacing an earlier copy from today, then keeps only the newest <paramref name="keep"/>.</summary>
    public static string Create(string databasePath, DateOnly today, Action<string> backup, int keep = Keep)
    {
        string destination = PathFor(databasePath, today);
        string temporary = destination + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Delete(temporary);
        try
        {
            backup(temporary);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
        Prune(databasePath, keep);
        return destination;
    }

    /// <summary>Deletes all but the newest <paramref name="keep"/> daily copies and returns the files removed.</summary>
    public static IReadOnlyList<string> Prune(string databasePath, int keep = Keep)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(keep, 1);
        var removed = new List<string>();
        foreach ((_, string file) in List(databasePath).Skip(keep))
        {
            try
            {
                File.Delete(file);
                removed.Add(file);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Someone has the copy open. It goes on the next pass.
            }
        }
        return removed;
    }

    [GeneratedRegex(@"^(?<stem>.+)-(?<day>\d{4}-\d{2}-\d{2})\.db$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayPattern();
}
