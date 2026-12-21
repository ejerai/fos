using FOS.Core;
using PdfSharp.Drawing;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace FOS.Tests;

public class PdfToolsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-pdf-" + Guid.NewGuid());

    public PdfToolsTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    // pages get different widths so order can be checked
    private string MakePdf(string name, params double[] widths)
    {
        var path = Path.Combine(_dir, name);
        using var document = new PdfDocument();

        foreach (var width in widths)
        {
            var page = document.AddPage();
            page.Width = XUnit.FromPoint(width);
            page.Height = XUnit.FromPoint(400);
        }

        document.Save(path);
        return path;
    }

    private static List<double> Widths(string path)
    {
        using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
        return document.Pages.Cast<PdfPage>().Select(p => (double)p.Width.Point).ToList();
    }

    [Fact]
    public void Merge_keeps_every_page_in_order()
    {
        var a = MakePdf("a.pdf", 300, 310);
        var b = MakePdf("b.pdf", 320, 330, 340);
        var output = Path.Combine(_dir, "merged.pdf");

        int pages = PdfTools.Merge(new[] { a, b }, output);

        Assert.Equal(5, pages);
        Assert.Equal("300,310,320,330,340", string.Join(",", Widths(output)));
    }

    [Fact]
    public void Extract_picks_the_requested_pages_in_the_typed_order()
    {
        var source = MakePdf("s.pdf", 300, 310, 320, 330, 340);
        var output = Path.Combine(_dir, "part.pdf");

        PdfTools.Extract(source, output, new[] { 4, 2 });

        Assert.Equal("330,310", string.Join(",", Widths(output)));
    }

    [Fact]
    public void SplitEach_writes_one_file_per_page()
    {
        var source = MakePdf("s.pdf", 300, 310, 320);
        var folder = Path.Combine(_dir, "pages");
        Directory.CreateDirectory(folder);

        PdfTools.SplitEach(source, folder, "s");

        Assert.Equal(3, Directory.GetFiles(folder).Length);
        Assert.Equal("310", string.Join(",", Widths(Path.Combine(folder, "s-p2.pdf"))));
    }

    [Fact]
    public void A_file_that_is_not_a_pdf_gives_a_clear_error()
    {
        var path = Path.Combine(_dir, "fake.pdf");
        File.WriteAllText(path, "not a pdf");

        var error = Assert.Throws<InvalidOperationException>(() => PdfTools.PageCount(path));

        Assert.Contains("fake.pdf", error.Message);
    }
}

