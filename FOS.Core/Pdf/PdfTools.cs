using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace FOS.Core;

internal static class PdfTools
{
    public static int PageCount(string path)
    {
        using var document = Open(path);
        return document.PageCount;
    }

    public static int Merge(IReadOnlyList<string> inputs, string outputPath)
    {
        var sources = new List<PdfDocument>();

        try
        {
            using var result = new PdfDocument();

            foreach (var input in inputs)
            {
                var source = Open(input);
                sources.Add(source);

                foreach (var page in source.Pages) result.AddPage(page);
            }

            // count before saving, a saved document is read-only
            int pages = result.PageCount;
            result.Save(outputPath);
            return pages;
        }
        finally
        {
            foreach (var source in sources) source.Dispose();
        }
    }

    public static void Extract(string inputPath, string outputPath, IReadOnlyList<int> pages)
    {
        using var source = Open(inputPath);
        using var result = new PdfDocument();

        foreach (var page in pages) result.AddPage(source.Pages[page - 1]);

        result.Save(outputPath);
    }

    public static void SplitEach(string inputPath, string folder, string baseName)
    {
        using var source = Open(inputPath);
        int digits = source.PageCount.ToString().Length;

        for (int i = 0; i < source.PageCount; i++)
        {
            using var result = new PdfDocument();
            result.AddPage(source.Pages[i]);
            result.Save(Path.Combine(folder, $"{baseName}-p{(i + 1).ToString("D" + digits)}.pdf"));
        }
    }

    private static PdfDocument Open(string path)
    {
        try
        {
            return PdfReader.Open(path, PdfDocumentOpenMode.Import);
        }
        catch (Exception ex) when (ex is not IOException)
        {
            throw new InvalidOperationException($"{Path.GetFileName(path)} is locked or not supported");
        }
    }
}