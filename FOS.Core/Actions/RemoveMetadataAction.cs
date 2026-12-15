namespace FOS.Core.Actions;

public sealed class RemoveMetadataAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };

    public string Label => "Clean Metadata";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Extensions.Contains(Path.GetExtension(p)));

    private sealed record Cleaned(string Name, long Before, long After, bool HadLocation);

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        try
        {
            return await Task.Run(() => Clean(paths));
        }
        catch (Exception ex)
        {
            return new ActionResult(false, "Failed: " + ex.Message);
        }
    }

    private static ActionResult Clean(IReadOnlyList<string> paths)
    {
        var cleaned = new List<Cleaned>();
        int unreadable = 0;

        foreach (var path in paths)
        {
            var original = File.ReadAllBytes(path);
            var result = MetadataStripper.Strip(original, Path.GetExtension(path));

            if (result == null)
            {
                unreadable++;
                continue;
            }

            if (!result.HadMetadata) continue;

            var dir = Path.GetDirectoryName(path) ?? "";
            var name = Path.GetFileNameWithoutExtension(path) + "-clean" + Path.GetExtension(path);
            var outPath = FileNaming.UniquePath(Path.Combine(dir, name));
            File.WriteAllBytes(outPath, result.Data);

            cleaned.Add(new Cleaned(Path.GetFileName(outPath), original.Length, result.Data.Length, result.HadLocation));
        }

        if (cleaned.Count == 0)
        {
            return new ActionResult(false, unreadable > 0
                ? "Could not read this image"
                : paths.Count == 1 ? "No metadata found" : "No metadata found in these images");
        }

        if (paths.Count == 1)
        {
            var one = cleaned[0];
            string what = one.HadLocation ? "location and camera info" : "metadata";
            return new ActionResult(true,
                $"{one.Name} ({what} removed, {FileNaming.FormatSize(one.Before)} → {FileNaming.FormatSize(one.After)})");
        }

        int withLocation = cleaned.Count(c => c.HadLocation);
        string message = $"{cleaned.Count} images cleaned";
        if (withLocation > 0) message += $", location removed from {withLocation}";
        if (unreadable > 0) message += $", {unreadable} could not be read";
        return new ActionResult(true, message);
    }
}