using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class NaturalFileNameComparerTests
{
    [Fact]
    public void Orders_numbers_like_Explorer()
    {
        if (!OperatingSystem.IsWindows()) return;

        var names = new[] { "scan (10).jpg", "scan (2).jpg", "scan (1).jpg" };
        var sorted = names.OrderBy(n => n, new NaturalFileNameComparer()).ToArray();

        Assert.Equal(new[] { "scan (1).jpg", "scan (2).jpg", "scan (10).jpg" }, sorted);
    }
}