using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;

namespace FOS.Core;

internal sealed record PdfCompressResult(bool HasImages, long Before, long After);

internal static class PdfImageCompressor
{
    private sealed record PdfImage(PdfDictionary Dictionary, byte[] Original, int Components);

    public static PdfCompressResult Compress(string path, string outPath, CompressGoal goal)
    {
        long before = new FileInfo(path).Length;
        long goalBytes = goal.GoalBytes(before);

        using var document = Open(path);
        var images = FindImages(document);
        if (images.Count == 0) return new PdfCompressResult(false, before, before);

        long fixedBytes = Math.Max(0, before - images.Sum(i => (long)i.Original.Length));
        var cache = new Dictionary<int, RecompressedImage?[]>();

        RecompressedImage?[] ResultsAt(int level)
        {
            if (!cache.TryGetValue(level, out var results))
            {
                var fresh = new RecompressedImage?[images.Count];
                Parallel.For(0, images.Count, i =>
                    fresh[i] = ImageRecompressor.RecompressWithSize(
                        images[i].Original, ".jpg", CompressLevels.All[level], true));
                cache[level] = results = fresh;
            }
            return results;
        }

        long SizeAt(int level)
        {
            var results = ResultsAt(level);
            long total = fixedBytes;
            for (int i = 0; i < images.Count; i++)
                total += results[i]?.Data.Length ?? images[i].Original.Length;
            return total;
        }

        int best = TargetSearch.FindLevel(CompressLevels.All.Count, goalBytes, SizeAt);
        var chosen = ResultsAt(best);

        for (int i = 0; i < images.Count; i++)
        {
            var result = chosen[i];
            if (result == null) continue;

            var dict = images[i].Dictionary;
            dict.Stream!.Value = result.Data;
            dict.Elements.SetInteger("/Width", result.Width);
            dict.Elements.SetInteger("/Height", result.Height);
            if (images[i].Components == 1) dict.Elements.SetName("/ColorSpace", "/DeviceRGB");
        }

        document.Save(outPath);
        return new PdfCompressResult(true, before, new FileInfo(outPath).Length);
    }

    private static PdfDocument Open(string path)
    {
        try
        {
            return PdfReader.Open(path, PdfDocumentOpenMode.Modify);
        }
        catch (Exception ex) when (ex is not IOException)
        {
            throw new InvalidOperationException("PDF is locked or not supported");
        }
    }

    // only plain JPEG images in RGB or gray are safe to re-encode
    private static List<PdfImage> FindImages(PdfDocument document)
    {
        var images = new List<PdfImage>();

        foreach (var item in document.Internals.GetAllObjects())
        {
            if (item is not PdfDictionary dict || dict.Stream == null) continue;
            if (dict.Elements.GetName("/Subtype") != "/Image") continue;
            if (dict.Elements.GetName("/Filter") != "/DCTDecode") continue;
            if (dict.Elements.ContainsKey("/Decode") || dict.Elements.ContainsKey("/Mask")) continue;
            if (dict.Elements.GetInteger("/BitsPerComponent") != 8) continue;

            int components = Components(dict);
            if (components == 0) continue;

            var bytes = dict.Stream.Value;
            if (bytes == null || bytes.Length == 0) continue;

            images.Add(new PdfImage(dict, bytes, components));
        }

        return images;
    }

    // 1 = gray, 3 = rgb, 0 = not supported
    private static int Components(PdfDictionary dict)
    {
        var space = dict.Elements["/ColorSpace"];
        if (space is PdfReference reference) space = reference.Value;

        switch (space)
        {
            case PdfName name:
                return name.Value == "/DeviceRGB" ? 3 : name.Value == "/DeviceGray" ? 1 : 0;

            case PdfArray array when array.Elements.Count == 2
                                     && array.Elements[0] is PdfName kind && kind.Value == "/ICCBased":
                var profile = array.Elements[1];
                if (profile is PdfReference profileRef) profile = profileRef.Value;
                return profile is PdfDictionary icc && icc.Elements.GetInteger("/N") == 3 ? 3 : 0;

            default:
                return 0;
        }
    }
}