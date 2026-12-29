using System.Text;

namespace FOS.Core;

internal static class CsvFormat
{
    public static string Escape(string field) =>
        field.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
            ? "\"" + field.Replace("\"", "\"\"") + "\""
            : field;

    // UTF-8 with a byte order mark, so Excel opens accents correctly
    public static void Write(string path, IEnumerable<string[]> rows)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true)) { NewLine = "\r\n" };

        foreach (var row in rows)
            writer.WriteLine(string.Join(",", row.Select(Escape)));
    }
}
