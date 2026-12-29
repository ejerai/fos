using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace FOS.Core;

internal static class OfficeCompressor
{
    private static readonly string[] MediaFolders = { "word/media/", "ppt/media/", "xl/media/" };

    public static int CountMedia(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        return zip.Entries.Count(e => IsMedia(e.FullName));
    }

    // slim = also drop parts Excel rebuilds by itself (calculation chain, preview picture)
    public static (int Changed, int Total) Compress(
        string inputPath, string outputPath, Func<byte[], string, byte[]?> recompress, bool slim = false)
    {
        int changed = 0;
        int total = 0;

        using var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var input = new ZipArchive(inputStream, ZipArchiveMode.Read);
        using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
        using var output = new ZipArchive(outputStream, ZipArchiveMode.Create);

        foreach (var entry in input.Entries)
        {
            if (slim && IsRemovable(entry.FullName)) continue;

            var target = output.CreateEntry(entry.FullName, CompressionLevel.SmallestSize);
            target.LastWriteTime = entry.LastWriteTime;

            using var source = entry.Open();
            using var destination = target.Open();

            if (slim && Patch(entry.FullName) is { } patch)
            {
                using var reader = new StreamReader(source, new UTF8Encoding(false));
                destination.Write(new UTF8Encoding(false).GetBytes(patch(reader.ReadToEnd())));
                continue;
            }

            // copy everything except images as is
            if (!IsMedia(entry.FullName))
            {
                source.CopyTo(destination);
                continue;
            }

            total++;
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            var original = buffer.ToArray();
            var smaller = recompress(original, Path.GetExtension(entry.FullName));

            if (smaller != null)
            {
                destination.Write(smaller);
                changed++;
            }
            else
            {
                destination.Write(original);
            }
        }

        return (changed, total);
    }

    private static bool IsRemovable(string name) =>
        name.Equals("xl/calcChain.xml", StringComparison.OrdinalIgnoreCase)
        || Regex.IsMatch(name, @"^docProps/thumbnail\.(jpe?g|png|emf|wmf)$", RegexOptions.IgnoreCase);

    // removes the references to the dropped parts
    private static Func<string, string>? Patch(string name)
    {
        if (name.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase))
            return xml => Regex.Replace(xml, "<Override\\b[^>]*PartName=\"/xl/calcChain\\.xml\"[^>]*/>", "");

        if (name.Equals("xl/_rels/workbook.xml.rels", StringComparison.OrdinalIgnoreCase))
            return xml => Regex.Replace(xml, "<Relationship\\b[^>]*Target=\"[^\"]*calcChain\\.xml\"[^>]*/>", "");

        if (name.Equals("_rels/.rels", StringComparison.OrdinalIgnoreCase))
            return xml => Regex.Replace(xml, "<Relationship\\b[^>]*Target=\"/?docProps/thumbnail\\.[a-z]+\"[^>]*/>", "", RegexOptions.IgnoreCase);

        return null;
    }

    private static bool IsMedia(string name) =>
        !name.EndsWith('/') && MediaFolders.Any(f => name.StartsWith(f, StringComparison.OrdinalIgnoreCase));
}
