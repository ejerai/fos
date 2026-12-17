namespace FOS.Core;

public static class NewFiles
{
    public static HashSet<string> Snapshot(string folder)
    {
        try
        {
            return new HashSet<string>(Directory.EnumerateFileSystemEntries(folder), StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    // the first file or folder created since the snapshot, or null
    public static string? FirstNew(string folder, HashSet<string> before)
    {
        try
        {
            return Directory.EnumerateFileSystemEntries(folder)
                .Where(p => !before.Contains(p))
                .OrderBy(CreatedAt)
                .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static DateTime CreatedAt(string path) =>
        File.Exists(path) ? File.GetCreationTimeUtc(path) : Directory.GetCreationTimeUtc(path);
}