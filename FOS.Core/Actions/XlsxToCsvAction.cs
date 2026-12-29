namespace FOS.Core.Actions;

public sealed class XlsxToCsvAction : IFileAction
{
    public string Label => "To CSV";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0
        && paths.All(p => Path.GetExtension(p).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
                          || Path.GetExtension(p).Equals(".xlsm", StringComparison.OrdinalIgnoreCase));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        try
        {
            return await Task.Run(() => Convert(paths));
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException)
        {
            return new ActionResult(false, "Failed: this workbook could not be read");
        }
        catch (Exception ex)
        {
            return new ActionResult(false, "Failed: " + ex.Message);
        }
    }

    private static ActionResult Convert(IReadOnlyList<string> paths)
    {
        var created = new List<string>();
        int rowCount = 0;

        foreach (var path in paths)
        {
            var sheets = XlsxReader.Read(path).Where(s => s.Rows.Count > 0).ToList();
            var dir = Path.GetDirectoryName(path) ?? "";
            var baseName = Path.GetFileNameWithoutExtension(path);

            foreach (var sheet in sheets)
            {
                // one sheet keeps the plain name, several sheets get their sheet name added
                var name = sheets.Count == 1 ? baseName : baseName + "-" + SafeName(sheet.Name);
                var outPath = FileNaming.UniquePath(Path.Combine(dir, name + ".csv"));

                CsvFormat.Write(outPath, sheet.Rows);
                created.Add(outPath);
                rowCount += sheet.Rows.Count;
            }
        }

        if (created.Count == 0)
            return new ActionResult(false, paths.Count == 1 ? "This workbook has no data" : "These workbooks have no data");

        if (created.Count == 1)
        {
            long size = new FileInfo(created[0]).Length;
            return new ActionResult(true, $"{Path.GetFileName(created[0])} ({rowCount} rows, {FileNaming.FormatSize(size)})");
        }

        return new ActionResult(true, $"{created.Count} CSV files saved ({rowCount} rows)");
    }

    private static string SafeName(string name)
    {
        foreach (var bad in Path.GetInvalidFileNameChars()) name = name.Replace(bad, '_');
        return name.Trim().Length == 0 ? "sheet" : name.Trim();
    }
}
