namespace FOS.Core.Actions;

public sealed class WordToPdfAction : IFileAction
{
    public string Label => "To PDF";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => string.Equals(Path.GetExtension(p), ".docx", StringComparison.OrdinalIgnoreCase));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var jobs = paths
            .Select(p => (Input: p, Output: FileNaming.UniquePath(Path.ChangeExtension(p, ".pdf"))))
            .ToList();

        try
        {
            await StaRunner.Run(() =>
            {
                if (WordInterop.IsWordInstalled)
                {
                    WordInterop.DocxToPdf(jobs);
                }
                else if (WordInterop.FindLibreOffice() is { } soffice)
                {
                    foreach (var (input, output) in jobs)
                        WordInterop.DocxToPdfWithLibreOffice(soffice, input, output);
                }
                else
                {
                    throw new InvalidOperationException("Install Microsoft Word or LibreOffice first");
                }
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

        return new ActionResult(true, $"{jobs.Count} documents converted to PDF");
    }

    private static string Friendly(Exception ex) =>
        ex is InvalidOperationException ? ex.Message : "Word could not convert this file";
}