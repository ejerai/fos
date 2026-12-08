using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FOS.Core;

internal static class WordInterop
{
    private const int ExportPdf = 17;
    private const int FormatDocx = 16;

    public static bool IsWordInstalled => Type.GetTypeFromProgID("Word.Application") != null;

    public static string? FindLibreOffice()
    {
        string[] roots =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
        };

        return roots
            .Select(r => Path.Combine(r, "LibreOffice", "program", "soffice.exe"))
            .FirstOrDefault(File.Exists);
    }

    public static void DocxToPdf(IReadOnlyList<(string Input, string Output)> jobs) =>
        WithWord(word =>
        {
            foreach (var (input, output) in jobs)
            {
                dynamic doc = word.Documents.Open(
                    FileName: input, ConfirmConversions: false, ReadOnly: true, AddToRecentFiles: false);
                try
                {
                    doc.ExportAsFixedFormat(output, ExportPdf);
                }
                finally
                {
                    doc.Close(false);
                }
            }
        });

    public static void PdfToDocx(IReadOnlyList<(string Input, string Output)> jobs) =>
        WithWord(word =>
        {
            foreach (var (input, output) in jobs)
            {
                dynamic doc = word.Documents.Open(
                    FileName: input, ConfirmConversions: false, ReadOnly: true, AddToRecentFiles: false);
                try
                {
                    doc.SaveAs2(FileName: output, FileFormat: FormatDocx);
                }
                finally
                {
                    doc.Close(false);
                }
            }
        });

    public static void DocxToPdfWithLibreOffice(string soffice, string input, string output)
    {
        var temp = Path.Combine(Path.GetTempPath(), "fos-" + Guid.NewGuid());
        Directory.CreateDirectory(temp);

        try
        {
            var info = new ProcessStartInfo(soffice)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                ArgumentList = { "--headless", "--convert-to", "pdf", "--outdir", temp, input }
            };

            using var process = Process.Start(info)!;
            if (!process.WaitForExit(120_000))
            {
                process.Kill(true);
                throw new InvalidOperationException("LibreOffice took too long");
            }

            var produced = Path.Combine(temp, Path.GetFileNameWithoutExtension(input) + ".pdf");
            if (!File.Exists(produced))
                throw new InvalidOperationException("LibreOffice could not convert this file");

            File.Move(produced, output, true);
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }

    private static void WithWord(Action<dynamic> work)
    {
        var type = Type.GetTypeFromProgID("Word.Application")
            ?? throw new InvalidOperationException("Microsoft Word is not installed");

        dynamic word = Activator.CreateInstance(type)!;
        try
        {
            word.Visible = false;
            word.DisplayAlerts = 0;
            work(word);
        }
        finally
        {
            try { word.Quit(false); } catch { /* already closed */ }
            Marshal.FinalReleaseComObject((object)word);
        }
    }
}