using SkiaSharp;

namespace FOS.Core.Actions;

public sealed class WatermarkAction : IFileAction
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly Func<string> _text;

    public WatermarkAction(Func<string> text)
    {
        _text = text;
    }

    public string Label => "Watermark";

    public bool CanHandle(IReadOnlyList<string> paths) =>
        paths.Count > 0 && paths.All(p => Extensions.Contains(Path.GetExtension(p)));

    public async Task<ActionResult> RunAsync(IReadOnlyList<string> paths)
    {
        var text = _text();
        var names = new List<string>();

        foreach (var path in paths)
        {
            try
            {
                names.Add(await Task.Run(() => Apply(path, text)));
            }
            catch (Exception ex)
            {
                return new ActionResult(false, "Failed: " + ex.Message);
            }
        }

        return names.Count == 1
            ? new ActionResult(true, $"{names[0]} (watermark added)")
            : new ActionResult(true, $"{names.Count} images watermarked");
    }

    private static string Apply(string path, string text)
    {
        var ext = Path.GetExtension(path);
        var kind = ext.ToLowerInvariant();
        bool jpeg = kind == ".jpg" || kind == ".jpeg";

        SKColor? background = jpeg ? SKColors.White : null;
        using var bitmap = ImageLoader.Load(path, 0, background);

        using (var canvas = new SKCanvas(bitmap))
        {
            Draw(canvas, bitmap.Width, bitmap.Height, text);
        }

        var (format, quality) = kind switch
        {
            ".png" => (SKEncodedImageFormat.Png, 100),
            ".webp" => (SKEncodedImageFormat.Webp, 90),
            _ => (SKEncodedImageFormat.Jpeg, 90)
        };

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, quality);
        if (data == null)
            throw new InvalidOperationException("Could not save the image");

        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path) + "-watermarked" + ext;
        var outPath = FileNaming.UniquePath(Path.Combine(dir, name));
        File.WriteAllBytes(outPath, data.ToArray());

        return Path.GetFileName(outPath);
    }

    private static void Draw(SKCanvas canvas, int width, int height, string text)
    {
        float size = Math.Max(16f, Math.Min(width, height) / 16f);

        using var typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        using var font = new SKFont(typeface, size);
        using var paint = new SKPaint { Color = new SKColor(200, 30, 30, 110), IsAntialias = true };

        float stepX = font.MeasureText(text) + size * 2;
        float stepY = size * 3.5f;
        float diagonal = MathF.Sqrt((float)width * width + (float)height * height);

        canvas.Save();
        canvas.Translate(width / 2f, height / 2f);
        canvas.RotateDegrees(-30);

        int row = 0;
        for (float y = -diagonal; y < diagonal; y += stepY, row++)
        {
            float shift = row % 2 == 0 ? 0 : stepX / 2;
            for (float x = -diagonal - shift; x < diagonal; x += stepX)
                canvas.DrawText(text, x, y, SKTextAlign.Left, font, paint);
        }

        canvas.Restore();
    }
}