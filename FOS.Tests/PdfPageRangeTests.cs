using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class PdfPageRangeTests
{
    private static string Join(PageRangeResult r) => string.Join(",", r.Pages);

    [Theory]
    [InlineData("3", 10, "3")]
    [InlineData("1-3", 10, "1,2,3")]
    [InlineData("1-3, 5", 10, "1,2,3,5")]
    [InlineData("8-", 10, "8,9,10")]
    [InlineData("-3", 10, "1,2,3")]
    [InlineData("5,1", 10, "5,1")]
    [InlineData("2-3;2", 10, "2,3")]
    [InlineData(" 4 - 6 ", 10, "4,5,6")]
    public void Valid_ranges_are_expanded(string text, int pageCount, string expected)
    {
        var result = PdfPageRange.Parse(text, pageCount);

        Assert.Null(result.Error);
        Assert.Equal(expected, Join(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("5-3")]
    [InlineData("11")]
    [InlineData("1-11")]
    [InlineData("1,,x")]
    public void Invalid_ranges_report_an_error(string text)
    {
        var result = PdfPageRange.Parse(text, 10);

        Assert.NotNull(result.Error);
        Assert.Equal(0, result.Pages.Count);
    }

    [Fact]
    public void The_error_for_a_missing_page_mentions_the_page_count()
    {
        var result = PdfPageRange.Parse("12", 10);

        Assert.Contains("10 pages", result.Error!);
    }
}