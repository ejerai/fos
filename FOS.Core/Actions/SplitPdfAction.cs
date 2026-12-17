namespace FOS.Core.Actions;

public sealed class SplitPdfAction : IFileAction
{
    private const int MaxPages = 200;

    public string Label => "Split Pages";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count == 1
        && string.Equals(Path.GetExtension(paths[0]), ".pdf", StringComparison.OrdinalIgnoreCase);

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        try
        {
            return await Task.Run(() => Split(paths[0]));
        }
        catch (Exception ex)
        {
            return new ActionResult(false, "Failed: " + ex.Message);
        }
    }

    private static ActionResult Split(string path)
    {
        int count = PdfTools.PageCount(path);

        if (count < 2)
            return new ActionResult(false, "This PDF has only one page");

        if (count > MaxPages)
            return new ActionResult(false, $"This PDF has {count} pages. Use Extract Pages above {MaxPages}");

        var dir = Path.GetDirectoryName(path) ?? "";
        var baseName = Path.GetFileNameWithoutExtension(path);
        var folder = UniqueFolder(Path.Combine(dir, baseName + "-pages"));
        Directory.CreateDirectory(folder);

        try
        {
            PdfTools.SplitEach(path, folder, baseName);
        }
        catch
        {
            Directory.Delete(folder, true);
            throw;
        }

        return new ActionResult(true, $"{count} pages saved in {Path.GetFileName(folder)}");
    }

    private static string UniqueFolder(string path)
    {
        if (!Directory.Exists(path)) return path;

        for (int i = 1; ; i++)
        {
            var candidate = $"{path} ({i})";
            if (!Directory.Exists(candidate)) return candidate;
        }
    }
}