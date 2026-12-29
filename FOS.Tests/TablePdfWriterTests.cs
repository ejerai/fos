using System.Text.RegularExpressions;
using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class TablePdfWriterTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-tpdf-" + Guid.NewGuid());

    public TablePdfWriterTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    [Fact]
    public void Width_uses_real_helvetica_metrics()
    {
        Assert.Equal(667.0 * 10 / 1000, TablePdfWriter.Width("A", false, 10));
        Assert.Equal(278.0 * 10 / 1000, TablePdfWriter.Width(" ", false, 10));
    }

    [Fact]
    public void Wrap_breaks_between_words()
    {
        var lines = TablePdfWriter.Wrap("hello wonderful world", 60, false, 8);

        Assert.True(lines.Count >= 2);
        foreach (var line in lines) Assert.True(TablePdfWriter.Width(line, false, 8) <= 60);
        Assert.Equal("hello wonderful world", string.Join(" ", lines));
    }

    [Fact]
    public void Wrap_cuts_a_word_that_is_wider_than_the_column()
    {
        var lines = TablePdfWriter.Wrap("Supercalifragilisticexpialidocious", 40, false, 8);

        Assert.True(lines.Count > 1);
        foreach (var line in lines) Assert.True(TablePdfWriter.Width(line, false, 8) <= 40.5);
        Assert.Equal("Supercalifragilisticexpialidocious", string.Concat(lines));
    }

    [Fact]
    public void Wrap_keeps_line_breaks_inside_a_cell()
    {
        var lines = TablePdfWriter.Wrap("one\ntwo", 100, false, 8);

        Assert.Equal(2, lines.Count);
    }

    [Fact]
    public void A_small_table_makes_one_valid_page()
    {
        var path = Path.Combine(_dir, "small.pdf");
        var rows = new List<string[]>
        {
            new[] { "Name", "City" },
            new[] { "Ana", "Jakarta" },
            new[] { "Budi (admin)", "Caf\u00E9 \u20AC5" }
        };

        int pages = TablePdfWriter.Write(path, rows);
        var text = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(path));

        Assert.Equal(1, pages);
        Assert.StartsWith("%PDF-1.4", text);
        Assert.EndsWith("%%EOF", text.TrimEnd());
        Assert.Single(Regex.Matches(text, "/Type /Page "));
    }

    [Fact]
    public void A_long_table_continues_on_more_pages()
    {
        var path = Path.Combine(_dir, "long.pdf");
        var rows = new List<string[]> { new[] { "No", "Value" } };
        for (int i = 1; i <= 300; i++) rows.Add(new[] { i.ToString(), "row " + i });

        int pages = TablePdfWriter.Write(path, rows);
        var text = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(path));

        Assert.True(pages > 2);
        Assert.Equal(pages, Regex.Matches(text, "/Type /Page ").Count);
    }

    [Fact]
    public void Rows_with_missing_cells_and_many_columns_still_write()
    {
        var path = Path.Combine(_dir, "wide.pdf");
        var header = Enumerable.Range(1, 25).Select(i => "Column " + i).ToArray();
        var rows = new List<string[]> { header, new[] { "only one" }, header.Select(h => h + " value").ToArray() };

        int pages = TablePdfWriter.Write(path, rows);

        Assert.True(pages >= 1);
        Assert.True(new FileInfo(path).Length > 500);
    }
}
