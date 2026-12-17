namespace FOS.Core.Actions;

public sealed class ExtractPdfPagesAction : IFileAction
{
    private readonly Func<int, string?> _askPages;

    public ExtractPdfPagesAction(Func<int, string?> askPages)
    {
        _askPages = askPages;
    }

    public string Label => "Extract Pages";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count == 1
        && string.Equals(Path.GetExtension(paths[0]), ".pdf", StringComparison.OrdinalIgnoreCase);

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var path = paths[0];
        string? outPath = null;

        try
        {
            int count = await Task.Run(() => PdfTools.PageCount(path));
            if (count < 2) return new ActionResult(false, "This PDF has only one page");

            var text = _askPages(count);
            if (text == null) return new ActionResult(false, "Cancelled");

            var range = PdfPageRange.Parse(text, count);
            if (range.Error != null) return new ActionResult(false, range.Error);

            var dir = Path.GetDirectoryName(path) ?? "";
            var name = Path.GetFileNameWithoutExtension(path) + "-extract.pdf";
            outPath = FileNaming.UniquePath(Path.Combine(dir, name));

            await Task.Run(() => PdfTools.Extract(path, outPath, range.Pages));

            long size = new FileInfo(outPath).Length;
            string pages = range.Pages.Count == 1 ? "1 page" : $"{range.Pages.Count} pages";
            return new ActionResult(true, $"{Path.GetFileName(outPath)} ({pages}, {FileNaming.FormatSize(size)})");
        }
        catch (Exception ex)
        {
            if (outPath != null && File.Exists(outPath)) File.Delete(outPath);
            return new ActionResult(false, "Failed: " + ex.Message);
        }
    }
}