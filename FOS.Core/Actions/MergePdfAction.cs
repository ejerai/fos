namespace FOS.Core.Actions;

public sealed class MergePdfAction : IFileAction
{
    public string Label => "Merge PDF";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count >= 2
        && paths.All(p => string.Equals(Path.GetExtension(p), ".pdf", StringComparison.OrdinalIgnoreCase));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        // same order as Explorer shows the names
        var ordered = paths.OrderBy(p => Path.GetFileName(p), new NaturalFileNameComparer()).ToList();

        var dir = Path.GetDirectoryName(ordered[0]) ?? "";
        var name = Path.GetFileNameWithoutExtension(ordered[0]) + "-merged.pdf";
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));

        try
        {
            int pages = await Task.Run(() => PdfTools.Merge(ordered, outPath));
            long size = new FileInfo(outPath).Length;

            return new ActionResult(true,
                $"{Path.GetFileName(outPath)} ({ordered.Count} PDFs, {pages} pages, {FileNaming.FormatSize(size)})");
        }
        catch (Exception ex)
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            return new ActionResult(false, "Failed: " + ex.Message);
        }
    }
}