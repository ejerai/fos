using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class FileNamingTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-tests-" + Guid.NewGuid());

    public FileNamingTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    [Fact]
    public void UniquePath_returns_the_same_path_when_it_is_free()
    {
        var path = Path.Combine(_dir, "photo-compressed.jpg");
        Assert.Equal(path, FileNaming.UniquePath(path));
    }

    [Fact]
    public void UniquePath_adds_a_counter_when_the_file_exists()
    {
        var path = Path.Combine(_dir, "photo-compressed.jpg");
        File.WriteAllText(path, "x");

        Assert.Equal(Path.Combine(_dir, "photo-compressed (1).jpg"), FileNaming.UniquePath(path));
    }

    [Fact]
    public void UniquePath_keeps_counting_up()
    {
        var path = Path.Combine(_dir, "report.docx");
        File.WriteAllText(path, "x");
        File.WriteAllText(Path.Combine(_dir, "report (1).docx"), "x");

        Assert.Equal(Path.Combine(_dir, "report (2).docx"), FileNaming.UniquePath(path));
    }

    [Theory]
    [InlineData(512, "1 KB")]
    [InlineData(2048, "2 KB")]
    [InlineData(1048576, "1.0 MB")]
    [InlineData(1572864, "1.5 MB")]
    public void FormatSize_uses_KB_below_one_MB_and_MB_above(long bytes, string expected)
    {
        Assert.Equal(expected, FileNaming.FormatSize(bytes));
    }
}