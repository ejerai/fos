using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class CsvTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-csv-" + Guid.NewGuid());

    public CsvTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    public void Escape_quotes_only_when_needed(string input, string expected)
    {
        Assert.Equal(expected, CsvFormat.Escape(input));
    }

    [Fact]
    public void Written_file_has_a_bom_and_reads_back_the_same()
    {
        var path = Path.Combine(_dir, "a.csv");
        var rows = new List<string[]>
        {
            new[] { "Name", "Note" },
            new[] { "Ana", "likes \"quotes\", commas" },
            new[] { "Budi", "two\nlines" }
        };

        CsvFormat.Write(path, rows);

        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);

        var back = CsvReader.Read(path);
        Assert.Equal(3, back.Count);
        Assert.Equal("likes \"quotes\", commas", back[1][1]);
        Assert.Equal("two\nlines", back[2][1]);
    }

    [Fact]
    public void Semicolon_files_are_detected()
    {
        var rows = CsvReader.Parse("a;b;c\n1;2;3\n");

        Assert.Equal(2, rows.Count);
        Assert.Equal(3, rows[0].Length);
        Assert.Equal("2", rows[1][1]);
    }

    [Fact]
    public void Tab_files_are_detected()
    {
        var rows = CsvReader.Parse("a\tb\n1\t2\n");

        Assert.Equal("b", rows[0][1]);
    }

    [Fact]
    public void Blank_lines_are_skipped_and_both_line_endings_work()
    {
        var rows = CsvReader.Parse("a,b\r\n\r\n1,2\r\n3,4");

        Assert.Equal(3, rows.Count);
        Assert.Equal("4", rows[2][1]);
    }

    [Fact]
    public void A_comma_inside_quotes_does_not_split_the_field()
    {
        var rows = CsvReader.Parse("x,\"a,b\",y\n");

        Assert.Equal(3, rows[0].Length);
        Assert.Equal("a,b", rows[0][1]);
    }

    [Fact]
    public void Empty_fields_are_kept()
    {
        var rows = CsvReader.Parse("a,,c\n,,\n");

        Assert.Equal("", rows[0][1]);
        Assert.Equal(3, rows[1].Length);
    }

    [Fact]
    public void Latin1_files_still_read_when_they_are_not_utf8()
    {
        var path = Path.Combine(_dir, "old.csv");
        File.WriteAllBytes(path, new byte[] { 0x4E, 0x61, 0x6D, 0x65, 0x0A, 0x43, 0x61, 0x66, 0xE9, 0x0A });

        var rows = CsvReader.Read(path);

        Assert.Equal("Caf\u00E9", rows[1][0]);
    }
}
