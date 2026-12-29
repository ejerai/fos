using System.IO.Compression;
using System.Text;
using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class XlsxSlimTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-slim-" + Guid.NewGuid());

    public XlsxSlimTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    private string MakeWorkbook()
    {
        var path = Path.Combine(_dir, "in.xlsx");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

        void Add(string name, string text)
        {
            using var s = zip.CreateEntry(name).Open();
            s.Write(Encoding.UTF8.GetBytes(text));
        }

        Add("[Content_Types].xml",
            "<Types xmlns=\"x\"><Default Extension=\"jpeg\" ContentType=\"image/jpeg\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"a\"/>" +
            "<Override PartName=\"/xl/calcChain.xml\" ContentType=\"b\"/></Types>");
        Add("_rels/.rels",
            "<Relationships xmlns=\"x\"><Relationship Id=\"rId1\" Type=\"officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"thumbnail\" Target=\"docProps/thumbnail.jpeg\"/></Relationships>");
        Add("xl/_rels/workbook.xml.rels",
            "<Relationships xmlns=\"x\"><Relationship Id=\"rId1\" Type=\"worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"calcChain\" Target=\"calcChain.xml\"/></Relationships>");
        Add("xl/workbook.xml", "<workbook/>");
        Add("xl/worksheets/sheet1.xml", "<worksheet/>");
        Add("xl/calcChain.xml", new string('c', 5000));
        Add("docProps/thumbnail.jpeg", new string('t', 5000));
        return path;
    }

    private static string Read(ZipArchive zip, string name)
    {
        using var reader = new StreamReader(zip.GetEntry(name)!.Open());
        return reader.ReadToEnd();
    }

    [Fact]
    public void Slim_drops_the_calculation_chain_and_the_preview_picture()
    {
        var input = MakeWorkbook();
        var output = Path.Combine(_dir, "out.xlsx");

        OfficeCompressor.Compress(input, output, (_, _) => null, true);

        using var zip = ZipFile.OpenRead(output);
        Assert.Null(zip.GetEntry("xl/calcChain.xml"));
        Assert.Null(zip.GetEntry("docProps/thumbnail.jpeg"));
        Assert.NotNull(zip.GetEntry("xl/worksheets/sheet1.xml"));
        Assert.True(new FileInfo(output).Length < new FileInfo(input).Length);
    }

    [Fact]
    public void Slim_removes_only_the_references_to_those_parts()
    {
        var input = MakeWorkbook();
        var output = Path.Combine(_dir, "out.xlsx");

        OfficeCompressor.Compress(input, output, (_, _) => null, true);

        using var zip = ZipFile.OpenRead(output);
        var types = Read(zip, "[Content_Types].xml");
        var root = Read(zip, "_rels/.rels");
        var book = Read(zip, "xl/_rels/workbook.xml.rels");

        Assert.DoesNotContain("calcChain", types);
        Assert.Contains("/xl/workbook.xml", types);
        Assert.DoesNotContain("thumbnail", root);
        Assert.Contains("xl/workbook.xml", root);
        Assert.DoesNotContain("calcChain", book);
        Assert.Contains("worksheets/sheet1.xml", book);
    }

    [Fact]
    public void Without_slim_every_part_is_kept()
    {
        var input = MakeWorkbook();
        var output = Path.Combine(_dir, "out.xlsx");

        OfficeCompressor.Compress(input, output, (_, _) => null, false);

        using var zip = ZipFile.OpenRead(output);
        Assert.NotNull(zip.GetEntry("xl/calcChain.xml"));
        Assert.NotNull(zip.GetEntry("docProps/thumbnail.jpeg"));
        Assert.Contains("calcChain", Read(zip, "xl/_rels/workbook.xml.rels"));
    }
}
