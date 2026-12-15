using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class MetadataStripperTests
{
    private static readonly byte[] IccTag = System.Text.Encoding.ASCII.GetBytes("ICC_PROFILE\0");

    private static byte[] Segment(byte marker, byte[] payload)
    {
        int length = payload.Length + 2;
        var bytes = new List<byte> { 0xFF, marker, (byte)(length >> 8), (byte)length };
        bytes.AddRange(payload);
        return bytes.ToArray();
    }

    private static byte[] Jpeg(params byte[][] segments)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        foreach (var segment in segments) bytes.AddRange(segment);
        bytes.AddRange(new byte[] { 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0x33, 0xFF, 0xD9 });
        return bytes.ToArray();
    }

    private static byte[] ExifPayload(int orientation, bool gps)
    {
        var tiff = new List<byte> { 0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08 };
        tiff.AddRange(new byte[] { 0x00, (byte)(gps ? 2 : 1) });
        tiff.AddRange(new byte[] { 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)orientation, 0x00, 0x00 });
        if (gps) tiff.AddRange(new byte[] { 0x88, 0x25, 0x00, 0x04, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00 });
        tiff.AddRange(new byte[] { 0x00, 0x00, 0x00, 0x00 });

        var payload = new List<byte> { 0x45, 0x78, 0x69, 0x66, 0x00, 0x00 };
        payload.AddRange(tiff);
        return payload.ToArray();
    }

    private static bool Contains(byte[] data, byte[] pattern) => data.AsSpan().IndexOf(pattern) >= 0;

    [Fact]
    public void Removes_exif_and_comments_but_keeps_the_picture_data()
    {
        var jfif = Segment(0xE0, new byte[] { 0x4A, 0x46, 0x49, 0x46, 0x00 });
        var data = Jpeg(jfif, Segment(0xE1, ExifPayload(1, true)), Segment(0xFE, new byte[] { 0x68, 0x69 }));

        var result = MetadataStripper.Strip(data, ".jpg");

        Assert.NotNull(result);
        Assert.True(result!.HadMetadata);
        Assert.True(Contains(result.Data, jfif));
        Assert.True(Contains(result.Data, new byte[] { 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0x33, 0xFF, 0xD9 }));
        Assert.False(Contains(result.Data, new byte[] { 0x45, 0x78, 0x69, 0x66 }));
        Assert.False(Contains(result.Data, new byte[] { 0xFF, 0xFE }));
    }

    [Fact]
    public void Keeps_the_color_profile()
    {
        var icc = Segment(0xE2, IccTag.Concat(new byte[] { 0x01, 0x01 }).ToArray());
        var data = Jpeg(icc, Segment(0xE1, ExifPayload(1, false)));

        var result = MetadataStripper.Strip(data, ".jpeg");

        Assert.True(Contains(result!.Data, icc));
    }

    [Fact]
    public void Keeps_only_the_rotation_when_the_photo_is_rotated()
    {
        var data = Jpeg(Segment(0xE1, ExifPayload(6, true)));

        var result = MetadataStripper.Strip(data, ".jpg");

        Assert.True(Contains(result!.Data, new byte[] { 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, 0x06 }));
        Assert.False(Contains(result.Data, new byte[] { 0x88, 0x25 }));
    }

    [Fact]
    public void Drops_the_exif_block_completely_when_the_photo_is_not_rotated()
    {
        var data = Jpeg(Segment(0xE1, ExifPayload(1, false)));

        var result = MetadataStripper.Strip(data, ".jpg");

        Assert.False(Contains(result!.Data, new byte[] { 0xFF, 0xE1 }));
    }

    [Fact]
    public void Detects_location_data()
    {
        Assert.True(MetadataStripper.Strip(Jpeg(Segment(0xE1, ExifPayload(1, true))), ".jpg")!.HadLocation);
        Assert.False(MetadataStripper.Strip(Jpeg(Segment(0xE1, ExifPayload(1, false))), ".jpg")!.HadLocation);
    }

    [Fact]
    public void Reports_a_file_with_nothing_to_remove()
    {
        var data = Jpeg(Segment(0xE0, new byte[] { 0x4A, 0x46, 0x49, 0x46, 0x00 }));

        Assert.False(MetadataStripper.Strip(data, ".jpg")!.HadMetadata);
    }

    [Fact]
    public void Rejects_files_that_are_not_real_images()
    {
        Assert.Null(MetadataStripper.Strip(new byte[] { 1, 2, 3, 4, 5, 6 }, ".jpg"));
        Assert.Null(MetadataStripper.Strip(new byte[] { 1, 2, 3, 4, 5, 6 }, ".png"));
        Assert.Null(MetadataStripper.Strip(Jpeg(), ".bmp"));
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        var bytes = new List<byte> { (byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length };
        bytes.AddRange(System.Text.Encoding.ASCII.GetBytes(type));
        bytes.AddRange(data);
        bytes.AddRange(new byte[] { 0, 0, 0, 0 });
        return bytes.ToArray();
    }

    [Fact]
    public void Png_text_chunks_are_removed_and_image_chunks_stay()
    {
        var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        bytes.AddRange(Chunk("IHDR", new byte[13]));
        bytes.AddRange(Chunk("tEXt", System.Text.Encoding.ASCII.GetBytes("Author\0Ezra")));
        bytes.AddRange(Chunk("pHYs", new byte[9]));
        bytes.AddRange(Chunk("IDAT", new byte[] { 1, 2, 3 }));
        bytes.AddRange(Chunk("IEND", Array.Empty<byte>()));

        var result = MetadataStripper.Strip(bytes.ToArray(), ".png");

        Assert.True(result!.HadMetadata);
        Assert.False(Contains(result.Data, System.Text.Encoding.ASCII.GetBytes("tEXt")));
        Assert.True(Contains(result.Data, System.Text.Encoding.ASCII.GetBytes("IDAT")));
        Assert.True(Contains(result.Data, System.Text.Encoding.ASCII.GetBytes("pHYs")));
        Assert.True(Contains(result.Data, System.Text.Encoding.ASCII.GetBytes("IEND")));
    }
}