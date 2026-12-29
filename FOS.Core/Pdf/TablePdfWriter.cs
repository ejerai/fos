using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace FOS.Core;

// draws a table as a PDF with the built-in Helvetica font, no font files needed
internal static class TablePdfWriter
{
    private const double Margin = 36;
    private const double Pad = 3;

    // Helvetica widths of the characters 32 to 255 (Windows-1252), in 1/1000 of the font size
    private static readonly short[] Regular =
    {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584, 761,
        556, 278, 222, 556, 333, 1000, 556, 556, 333, 1000, 667, 333, 1000, 278, 611, 278,
        278, 222, 222, 333, 333, 350, 556, 1000, 333, 1000, 500, 333, 944, 278, 500, 667,
        278, 333, 556, 556, 556, 556, 260, 556, 333, 737, 370, 556, 584, 333, 737, 333,
        400, 584, 333, 333, 333, 556, 537, 278, 333, 333, 365, 556, 834, 834, 834, 611,
        667, 667, 667, 667, 667, 667, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278,
        722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611,
        556, 556, 556, 556, 556, 556, 889, 500, 556, 556, 556, 556, 278, 278, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 584, 611, 556, 556, 556, 556, 500, 556, 500
    };

    private static readonly short[] Bold =
    {
        278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611,
        975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556,
        333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611,
        611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584, 761,
        556, 278, 278, 556, 500, 1000, 556, 556, 333, 1000, 667, 333, 1000, 278, 611, 278,
        278, 278, 278, 500, 500, 350, 556, 1000, 333, 1000, 556, 333, 944, 278, 500, 667,
        278, 333, 556, 556, 556, 556, 280, 556, 333, 737, 370, 556, 584, 333, 737, 333,
        400, 584, 333, 333, 333, 611, 556, 278, 333, 333, 365, 556, 834, 834, 834, 611,
        722, 722, 722, 722, 722, 722, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278,
        722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611,
        556, 556, 556, 556, 556, 556, 889, 556, 556, 556, 556, 556, 278, 278, 278, 278,
        611, 611, 611, 611, 611, 611, 611, 584, 611, 611, 611, 611, 611, 556, 611, 556
    };

    private static readonly Dictionary<char, byte> Special = new()
    {
        ['\u20AC'] = 0x80, ['\u201A'] = 0x82, ['\u0192'] = 0x83, ['\u201E'] = 0x84, ['\u2026'] = 0x85,
        ['\u2020'] = 0x86, ['\u2021'] = 0x87, ['\u02C6'] = 0x88, ['\u2030'] = 0x89, ['\u0160'] = 0x8A,
        ['\u2039'] = 0x8B, ['\u0152'] = 0x8C, ['\u017D'] = 0x8E, ['\u2018'] = 0x91, ['\u2019'] = 0x92,
        ['\u201C'] = 0x93, ['\u201D'] = 0x94, ['\u2022'] = 0x95, ['\u2013'] = 0x96, ['\u2014'] = 0x97,
        ['\u02DC'] = 0x98, ['\u2122'] = 0x99, ['\u0161'] = 0x9A, ['\u203A'] = 0x9B, ['\u0153'] = 0x9C,
        ['\u017E'] = 0x9E, ['\u0178'] = 0x9F
    };

    private static byte ToByte(char c)
    {
        if (c >= 32 && c < 127) return (byte)c;
        if (c >= 0xA0 && c <= 0xFF) return (byte)c;
        return Special.TryGetValue(c, out var b) ? b : (byte)'?';
    }

    private static string Fmt(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    internal static double Width(string text, bool bold, double size)
    {
        var table = bold ? Bold : Regular;
        double sum = 0;

        foreach (var ch in text)
        {
            int code = ToByte(ch);
            sum += table[code - 32];
        }

        return sum * size / 1000.0;
    }

    // splits a cell into lines that fit the width; very long words are cut
    internal static List<string> Wrap(string text, double maxWidth, bool bold, double size)
    {
        var lines = new List<string>();

        foreach (var paragraph in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var current = "";

            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var trial = current.Length == 0 ? word : current + " " + word;

                if (Width(trial, bold, size) <= maxWidth)
                {
                    current = trial;
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = "";
                }

                var piece = word;
                while (Width(piece, bold, size) > maxWidth && piece.Length > 1)
                {
                    int cut = piece.Length - 1;
                    while (cut > 1 && Width(piece[..cut], bold, size) > maxWidth) cut--;

                    lines.Add(piece[..cut]);
                    piece = piece[cut..];
                }

                current = piece;
            }

            lines.Add(current);
        }

        return lines;
    }

    private static double[] NaturalWidths(List<string[]> rows, int columns, double size, double cap)
    {
        var widths = new double[columns];

        for (int r = 0; r < rows.Count; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                foreach (var line in rows[r][c].Replace("\r", "").Split('\n'))
                    widths[c] = Math.Max(widths[c], Width(line, r == 0, size) + 2 * Pad);
            }
        }

        for (int c = 0; c < columns; c++) widths[c] = Math.Min(widths[c], cap);
        return widths;
    }

    private static double[] FitColumns(double[] natural, double avail)
    {
        double sum = natural.Sum();
        if (sum <= avail) return natural;

        double min = Math.Max(8, Math.Min(26, avail / natural.Length));
        var widths = natural.Select(w => Math.Max(min, w * avail / sum)).ToArray();

        // the minimum width can push the total over again, take it back from the wide columns
        double excess = widths.Sum() - avail;
        double reducible = widths.Where(w => w > min).Sum(w => w - min);

        if (excess > 0 && reducible > 0)
        {
            for (int c = 0; c < widths.Length; c++)
            {
                if (widths[c] > min) widths[c] -= excess * (widths[c] - min) / reducible;
            }
        }

        return widths;
    }

    private static string Escape(string text)
    {
        var sb = new StringBuilder();

        foreach (var ch in text)
        {
            byte b = ToByte(ch);
            if (b < 32) { sb.Append(' '); continue; }
            if (b == '(' || b == ')' || b == '\\') sb.Append('\\');
            sb.Append((char)b);
        }

        return sb.ToString();
    }

    private static void DrawRow(StringBuilder sb, double[] widths, List<string>[] cells,
        double top, double height, double size, bool header)
    {
        double lineHeight = size * 1.25;

        if (header)
        {
            sb.Append("0.92 g ").Append(Fmt(Margin)).Append(' ').Append(Fmt(top - height)).Append(' ')
              .Append(Fmt(widths.Sum())).Append(' ').Append(Fmt(height)).Append(" re f 0 g\n");
        }

        sb.Append("0.6 G 0.4 w\n");

        double x = Margin;
        for (int c = 0; c < widths.Length; c++)
        {
            sb.Append(Fmt(x)).Append(' ').Append(Fmt(top - height)).Append(' ')
              .Append(Fmt(widths[c])).Append(' ').Append(Fmt(height)).Append(" re S\n");

            double baseline = top - Pad - size * 0.9;
            sb.Append("BT /").Append(header ? "F2" : "F1").Append(' ').Append(Fmt(size)).Append(" Tf\n");

            for (int k = 0; k < cells[c].Count; k++)
            {
                sb.Append("1 0 0 1 ").Append(Fmt(x + Pad)).Append(' ').Append(Fmt(baseline - k * lineHeight))
                  .Append(" Tm (").Append(Escape(cells[c][k])).Append(") Tj\n");
            }

            sb.Append("ET\n");
            x += widths[c];
        }
    }

    // the first row is the header; returns the number of pages
    public static int Write(string path, IReadOnlyList<string[]> source)
    {
        int columns = Math.Max(1, source.Max(r => r.Length));
        var rows = source.Select(r =>
        {
            var padded = new string[columns];
            for (int c = 0; c < columns; c++) padded[c] = c < r.Length ? r[c] : "";
            return padded;
        }).ToList();

        // the first layout where the natural column widths fit the page
        var options = new (bool Landscape, double Size)[] { (false, 8), (true, 8), (true, 7), (true, 6) };
        var chosen = options[^1];

        foreach (var option in options)
        {
            double a = (option.Landscape ? 842 : 595) - 2 * Margin;
            if (NaturalWidths(rows, columns, option.Size, a * 0.45).Sum() <= a)
            {
                chosen = option;
                break;
            }
        }

        double pageW = chosen.Landscape ? 842 : 595;
        double pageH = chosen.Landscape ? 595 : 842;
        double size = chosen.Size;
        double avail = pageW - 2 * Margin;
        double lineHeight = size * 1.25;
        double bottom = Margin + 12;

        var widths = FitColumns(NaturalWidths(rows, columns, size, avail * 0.45), avail);

        List<string>[] Layout(string[] row, bool header)
        {
            var cells = new List<string>[columns];
            for (int c = 0; c < columns; c++) cells[c] = Wrap(row[c], widths[c] - 2 * Pad, header, size);
            return cells;
        }

        double HeightOf(List<string>[] cells, int maxLines) =>
            Math.Min(cells.Max(l => l.Count), maxLines) * lineHeight + 2 * Pad;

        var headerCells = Layout(rows[0], true);
        foreach (var l in headerCells) if (l.Count > 6) l.RemoveRange(6, l.Count - 6);
        double headerHeight = HeightOf(headerCells, 6);
        int maxLines = Math.Max(1, (int)((pageH - Margin - bottom - headerHeight - 2 * Pad) / lineHeight));

        var pages = new List<StringBuilder>();
        StringBuilder page = null!;
        double y = 0;

        void NewPage()
        {
            page = new StringBuilder();
            pages.Add(page);
            y = pageH - Margin;

            DrawRow(page, widths, headerCells, y, headerHeight, size, true);
            y -= headerHeight;
        }

        NewPage();

        for (int r = 1; r < rows.Count; r++)
        {
            var cells = Layout(rows[r], false);

            // a row taller than a whole page is cut
            foreach (var l in cells) if (l.Count > maxLines) l.RemoveRange(maxLines, l.Count - maxLines);

            double height = HeightOf(cells, maxLines);
            if (y - height < bottom) NewPage();

            DrawRow(page, widths, cells, y, height, size, false);
            y -= height;
        }

        for (int i = 0; i < pages.Count; i++)
        {
            string label = $"Page {i + 1} of {pages.Count}";
            double x = pageW / 2 - Width(label, false, 7) / 2;
            pages[i].Append("0.4 g BT /F1 7 Tf 1 0 0 1 ").Append(Fmt(x)).Append(" 20 Tm (").Append(Escape(label)).Append(") Tj ET\n");
        }

        return Save(path, pages, pageW, pageH);
    }

    private static int Save(string path, List<StringBuilder> pages, double pageW, double pageH)
    {
        using var ms = new MemoryStream();
        var offsets = new List<long>();

        void Put(string s) => ms.Write(Encoding.Latin1.GetBytes(s));

        void Object(string body)
        {
            offsets.Add(ms.Position);
            Put($"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }

        Put("%PDF-1.4\n%\u00E2\u00E3\u00CF\u00D3\n");

        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{5 + 2 * i} 0 R"));

        Object("<< /Type /Catalog /Pages 2 0 R >>");
        Object($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>");
        Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (int i = 0; i < pages.Count; i++)
        {
            Object($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Fmt(pageW)} {Fmt(pageH)}] " +
                   $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + 2 * i} 0 R >>");

            byte[] raw = Encoding.Latin1.GetBytes(pages[i].ToString());
            using var packed = new MemoryStream();
            using (var z = new ZLibStream(packed, CompressionLevel.SmallestSize, true)) z.Write(raw);
            var data = packed.ToArray();

            offsets.Add(ms.Position);
            Put($"{offsets.Count} 0 obj\n<< /Filter /FlateDecode /Length {data.Length} >>\nstream\n");
            ms.Write(data);
            Put("\nendstream\nendobj\n");
        }

        long xref = ms.Position;
        Put($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Put($"{offset:D10} 00000 n \n");
        Put($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");

        File.WriteAllBytes(path, ms.ToArray());
        return pages.Count;
    }
}
