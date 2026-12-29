using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FOS.Core;

internal sealed record XlsxSheet(string Name, List<string[]> Rows);

// reads the stored values of an .xlsx workbook, without Excel
internal static class XlsxReader
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Pkg = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static List<XlsxSheet> Read(string path)
    {
        using var zip = ZipFile.OpenRead(path);

        var workbook = Load(zip, "xl/workbook.xml")
                       ?? throw new InvalidOperationException("This is not a valid Excel workbook");

        var shared = ReadSharedStrings(zip);
        var dateStyles = ReadDateStyles(zip);

        var targets = Load(zip, "xl/_rels/workbook.xml.rels")?.Root?.Elements(Pkg + "Relationship")
            .ToDictionary(r => (string)r.Attribute("Id")!, r => (string)r.Attribute("Target")!)
            ?? new Dictionary<string, string>();

        var sheets = new List<XlsxSheet>();

        foreach (var sheet in workbook.Root!.Descendants(Main + "sheet"))
        {
            var id = (string?)sheet.Attribute(Rel + "id");
            if (id == null || !targets.TryGetValue(id, out var target)) continue;

            var part = target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
            var doc = Load(zip, part);

            // chart sheets have no cells
            if (doc?.Root == null || doc.Root.Name != Main + "worksheet") continue;

            sheets.Add(new XlsxSheet((string?)sheet.Attribute("name") ?? "Sheet", ReadRows(doc, shared, dateStyles)));
        }

        return sheets;
    }

    private static XDocument? Load(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry == null) return null;

        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    private static string TextOf(XElement element) =>
        string.Concat(element.Descendants(Main + "t")
            .Where(t => t.Parent?.Name != Main + "rPh")
            .Select(t => t.Value));

    private static List<string> ReadSharedStrings(ZipArchive zip)
    {
        var doc = Load(zip, "xl/sharedStrings.xml");
        if (doc?.Root == null) return new List<string>();

        return doc.Root.Elements(Main + "si").Select(TextOf).ToList();
    }

    private static HashSet<int> ReadDateStyles(ZipArchive zip)
    {
        var styles = new HashSet<int>();
        var doc = Load(zip, "xl/styles.xml");
        if (doc?.Root == null) return styles;

        var custom = doc.Root.Element(Main + "numFmts")?.Elements(Main + "numFmt")
            .ToDictionary(n => (int)n.Attribute("numFmtId")!, n => (string)n.Attribute("formatCode")!)
            ?? new Dictionary<int, string>();

        int index = 0;
        foreach (var xf in doc.Root.Element(Main + "cellXfs")?.Elements(Main + "xf") ?? Enumerable.Empty<XElement>())
        {
            if (IsDateFormat((int?)xf.Attribute("numFmtId") ?? 0, custom)) styles.Add(index);
            index++;
        }

        return styles;
    }

    private static bool IsDateFormat(int id, Dictionary<int, string> custom)
    {
        if (id is >= 14 and <= 22 or >= 27 and <= 36 or >= 45 and <= 47 or >= 50 and <= 58) return true;
        if (!custom.TryGetValue(id, out var code)) return false;

        // text in quotes, escaped characters and [color] or [locale] parts do not count
        var stripped = Regex.Replace(code, "\"[^\"]*\"|\\\\.|\\[[^\\]]*\\]", "");
        return Regex.IsMatch(stripped, "[dyhms]", RegexOptions.IgnoreCase);
    }

    private static int ColumnIndex(string reference)
    {
        int index = 0;

        foreach (var ch in reference)
        {
            if (!char.IsLetter(ch)) break;
            index = index * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
        }

        return index;
    }

    private static List<string[]> ReadRows(XDocument doc, List<string> shared, HashSet<int> dateStyles)
    {
        var cells = new Dictionary<(int Row, int Col), string>();
        int maxRow = 0;
        int maxCol = 0;
        int rowNumber = 0;

        foreach (var row in doc.Descendants(Main + "row"))
        {
            rowNumber = (int?)row.Attribute("r") ?? rowNumber + 1;
            int col = 0;

            foreach (var c in row.Elements(Main + "c"))
            {
                var reference = (string?)c.Attribute("r");
                col = reference != null ? ColumnIndex(reference) : col + 1;

                var value = CellText(c, shared, dateStyles);
                if (value.Length == 0) continue;

                cells[(rowNumber, col)] = value;
                maxRow = Math.Max(maxRow, rowNumber);
                maxCol = Math.Max(maxCol, col);
            }
        }

        var rows = new List<string[]>();

        for (int r = 1; r <= maxRow; r++)
        {
            var line = new string[maxCol];

            for (int c = 1; c <= maxCol; c++)
                line[c - 1] = cells.TryGetValue((r, c), out var text) ? text : "";

            rows.Add(line);
        }

        return rows;
    }

    private static string CellText(XElement c, List<string> shared, HashSet<int> dateStyles)
    {
        string type = (string?)c.Attribute("t") ?? "n";
        var v = (string?)c.Element(Main + "v");

        switch (type)
        {
            case "s":
                return int.TryParse(v, out var i) && i >= 0 && i < shared.Count ? shared[i] : "";

            case "inlineStr":
                var inline = c.Element(Main + "is");
                return inline == null ? "" : TextOf(inline);

            case "b":
                return v == "1" ? "TRUE" : "FALSE";

            case "str":
            case "e":
            case "d":
                return v ?? "";

            default:
                if (v == null) return "";
                if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) return v;

                int style = (int?)c.Attribute("s") ?? 0;
                return dateStyles.Contains(style) ? FormatDate(number) : FormatNumber(number);
        }
    }

    // like Excel's General format: 15 significant digits
    private static string FormatNumber(double n)
    {
        if (Math.Abs(n % 1) < 1e-12 && Math.Abs(n) < 1e15)
            return ((long)Math.Round(n)).ToString(CultureInfo.InvariantCulture);

        return n.ToString("G15", CultureInfo.InvariantCulture);
    }

    private static string FormatDate(double n)
    {
        try
        {
            var date = DateTime.FromOADate(n);
            date = new DateTime((date.Ticks + TimeSpan.TicksPerSecond / 2) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond);

            if (n >= 0 && n < 1) return date.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            return date.TimeOfDay == TimeSpan.Zero
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }
        catch (ArgumentException)
        {
            return FormatNumber(n);
        }
    }
}
