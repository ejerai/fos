namespace FOS.Core.Actions;

public sealed class PdfToWordAction : IFileAction
{
    public string Label => "To Word";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => string.Equals(Path.GetExtension(p), ".pdf", StringComparison.OrdinalIgnoreCase));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var jobs = paths
            .Select(p => (Input: p, Output: FileNaming.UniquePath(Path.ChangeExtension(p, ".docx"))))
            .ToList();

        try
        {
            await StaRunner.Run(() =>
            {
                WordInterop.PdfToDocx(jobs);
                return true;
            });
        }
        catch (Exception ex)
        {
            return new ActionResult(false, "Failed: " + Friendly(ex));
        }

        if (jobs.Count == 1)
        {
            long size = new FileInfo(jobs[0].Output).Length;
            return new ActionResult(true, $"{Path.GetFileName(jobs[0].Output)} ({FileNaming.FormatSize(size)})");
        }

        return new ActionResult(true, $"{jobs.Count} PDFs converted to Word");
    }

    private static string Friendly(Exception ex) =>
        ex is InvalidOperationException ? ex.Message : "Word could not convert this file";
}