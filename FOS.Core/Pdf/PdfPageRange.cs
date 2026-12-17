namespace FOS.Core;

internal sealed record PageRangeResult(IReadOnlyList<int> Pages, string? Error);

internal static class PdfPageRange
{
    // "1-3, 5, 8-" -> 1,2,3,5,8..last (1-based, keeps the typed order, no duplicates)
    public static PageRangeResult Parse(string? text, int pageCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Fail("Type the pages you want, for example 1-3, 5");

        var pages = new List<int>();

        foreach (var raw in text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var part = raw.Trim();
            if (part.Length == 0) continue;

            int from;
            int to;
            int dash = part.IndexOf('-');

            if (dash < 0)
            {
                if (!int.TryParse(part, out from)) return Fail($"\"{part}\" is not a page number");
                to = from;
            }
            else
            {
                var left = part[..dash].Trim();
                var right = part[(dash + 1)..].Trim();

                if (left.Length == 0) from = 1;
                else if (!int.TryParse(left, out from)) return Fail($"\"{left}\" is not a page number");

                if (right.Length == 0) to = pageCount;
                else if (!int.TryParse(right, out to)) return Fail($"\"{right}\" is not a page number");
            }

            if (from < 1 || to < 1) return Fail("Page numbers start at 1");
            if (from > to) return Fail($"{part} is not a valid range");
            if (to > pageCount) return Fail($"Page {to} does not exist, this PDF has {pageCount} pages");

            for (int page = from; page <= to; page++)
            {
                if (!pages.Contains(page)) pages.Add(page);
            }
        }

        return pages.Count == 0 ? Fail("Type the pages you want, for example 1-3, 5") : new PageRangeResult(pages, null);
    }

    private static PageRangeResult Fail(string message) => new(Array.Empty<int>(), message);
}