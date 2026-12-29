using System.IO.Compression;
using System.Text;
using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class XlsxReaderTests : IDisposable
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-xlsx-" + Guid.NewGuid());

    public XlsxReaderTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    private string MakeWorkbook()
    {
        var path = Path.Combine(_dir, "book.xlsx");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

        void Add(string name, string text)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.Write(text);
        }

        Add("xl/workbook.xml",
            $"<workbook xmlns=\"{Main}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>" +
            "<sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/><sheet name=\"Empty\" sheetId=\"2\" r:id=\"rId2\"/></sheets></workbook>");

        Add("xl/_rels/workbook.xml.rels",
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"x/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"x/worksheet\" Target=\"/xl/worksheets/sheet2.xml\"/></Relationships>");

        Add("xl/sharedStrings.xml",
            $"<sst xmlns=\"{Main}\"><si><t>Name</t></si><si><t>Hello, world</t></si>" +
            "<si><r><t>Rich </t></r><r><t>text</t></r></si></sst>");

        Add("xl/styles.xml",
            $"<styleSheet xmlns=\"{Main}\"><numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"dd/mm/yyyy\"/></numFmts>" +
            "<cellXfs count=\"4\"><xf numFmtId=\"0\"/><xf numFmtId=\"14\"/><xf numFmtId=\"164\"/><xf numFmtId=\"10\"/></cellXfs></styleSheet>");

        Add("xl/worksheets/sheet1.xml",
            $"<worksheet xmlns=\"{Main}\"><sheetData>" +
            "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"s\"><v>1</v></c><c r=\"C1\" t=\"s\"><v>2</v></c></row>" +
            "<row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>Ana</t></is></c><c r=\"B2\"><v>42</v></c><c r=\"C2\"><v>0.30000000000000004</v></c>" +
            "<c r=\"D2\" s=\"1\"><v>45000</v></c><c r=\"E2\" t=\"b\"><v>1</v></c></row>" +
            "<row r=\"4\"><c r=\"A4\"><v>1234567</v></c><c r=\"C4\" s=\"2\"><v>45000.5</v></c><c r=\"D4\" s=\"3\"><v>0.5</v></c><c r=\"E4\" t=\"str\"><v>done</v></c></row>" +
            "</sheetData></worksheet>");

        Add("xl/worksheets/sheet2.xml", $"<worksheet xmlns=\"{Main}\"><sheetData/></worksheet>");
        return path;
    }

    [Fact]
    public void Reads_the_sheets_in_order()
    {
        var sheets = XlsxReader.Read(MakeWorkbook());

        Assert.Equal(2, sheets.Count);
        Assert.Equal("Data", sheets[0].Name);
        Assert.Equal("Empty", sheets[1].Name);
        Assert.Empty(sheets[1].Rows);
    }

    [Fact]
    public void Shared_inline_and_rich_text_are_read()
    {
        var rows = XlsxReader.Read(MakeWorkbook())[0].Rows;

        Assert.Equal("Name", rows[0][0]);
        Assert.Equal("Hello, world", rows[0][1]);
        Assert.Equal("Rich text", rows[0][2]);
        Assert.Equal("Ana", rows[1][0]);
    }

    [Fact]
    public void Numbers_booleans_and_formula_text_are_formatted_like_excel()
    {
        var rows = XlsxReader.Read(MakeWorkbook())[0].Rows;

        Assert.Equal("42", rows[1][1]);
        Assert.Equal("0.3", rows[1][2]);
        Assert.Equal("TRUE", rows[1][4]);
        Assert.Equal("1234567", rows[3][0]);
        Assert.Equal("done", rows[3][4]);
    }

    [Fact]
    public void Dates_use_the_cell_format_and_keep_the_time_when_there_is_one()
    {
        var rows = XlsxReader.Read(MakeWorkbook())[0].Rows;

        Assert.Equal("2023-03-15", rows[1][3]);
        Assert.Equal("2023-03-15 12:00:00", rows[3][2]);
    }

    [Fact]
    public void A_percent_format_is_not_mistaken_for_a_date()
    {
        var rows = XlsxReader.Read(MakeWorkbook())[0].Rows;

        Assert.Equal("0.5", rows[3][3]);
    }

    [Fact]
    public void Missing_rows_and_cells_become_empty_text_and_all_rows_are_equally_wide()
    {
        var rows = XlsxReader.Read(MakeWorkbook())[0].Rows;

        Assert.Equal(4, rows.Count);
        Assert.Equal("", rows[2][0]);
        Assert.Equal(5, rows[0].Length);
        Assert.Equal(5, rows[3].Length);
    }

    [Fact]
    public void A_file_that_is_not_a_workbook_is_rejected()
    {
        var path = Path.Combine(_dir, "empty.xlsx");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            zip.CreateEntry("hello.txt");

        Assert.Throws<InvalidOperationException>(() => XlsxReader.Read(path));
    }
}
