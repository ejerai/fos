namespace FOS.Core.Actions;

public sealed class CsvToPdfAction : IFileAction
{
    private const int MaxRows = 50_000;

    public string Label => "To PDF";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Path.GetExtension(p).Equals(".csv", StringComparison.OrdinalIgnoreCase));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var made = new List<(string Path, int Rows, int Pages)>();

        foreach (var path in paths)
        {
            string? outPath = null;

            try
            {
                var rows = await Task.Run(() => CsvReader.Read(path));

                if (rows.Count == 0)
                    return new ActionResult(false, "This CSV file is empty");

                if (rows.Count > MaxRows)
                    return new ActionResult(false, $"This CSV has {rows.Count} rows, the limit is {MaxRows}");

                var dir = Path.GetDirectoryName(path) ?? "";
                outPath = FileNaming.UniquePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + ".pdf"));

                int pages = await Task.Run(() => TablePdfWriter.Write(outPath, rows));
                made.Add((outPath, rows.Count, pages));
            }
            catch (Exception ex)
            {
                if (outPath != null && File.Exists(outPath)) File.Delete(outPath);
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        if (made.Count == 1)
        {
            var one = made[0];
            long size = new FileInfo(one.Path).Length;
            return new ActionResult(true,
                $"{Path.GetFileName(one.Path)} ({one.Rows} rows, {one.Pages} pages, {FileNaming.FormatSize(size)})");
        }

        return new ActionResult(true, $"{made.Count} CSV files converted to PDF");
    }
}
