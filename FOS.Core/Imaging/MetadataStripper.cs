using System.Text;

namespace FOS.Core;

internal sealed record StripResult(byte[] Data, bool HadMetadata, bool HadLocation);

internal static class MetadataStripper
{
    private static readonly HashSet<string> KeepPngChunks = new()
    {
        "tRNS", "gAMA", "cHRM", "sRGB", "iCCP", "sBIT", "pHYs", "bKGD", "hIST",
        "acTL", "fcTL", "fdAT", "cICP"
    };

    public static StripResult? Strip(byte[] data, string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => StripJpeg(data),
            ".png" => StripPng(data),
            _ => null
        };

    private static StripResult? StripJpeg(byte[] d)
    {
        if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return null;

        var output = new MemoryStream(d.Length);
        output.Write(d, 0, 2);

        bool hadMetadata = false;
        bool hadLocation = false;
        bool wroteOrientation = false;
        int pos = 2;

        while (pos + 1 < d.Length)
        {
            if (d[pos] != 0xFF) return null;
            int marker = d[pos + 1];

            if (marker == 0xFF)
            {
                pos++;
                continue;
            }

            // scan data or end of image: copy the rest as is
            if (marker == 0xDA || marker == 0xD9)
            {
                output.Write(d, pos, d.Length - pos);
                return new StripResult(output.ToArray(), hadMetadata, hadLocation);
            }

            if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD8))
            {
                output.Write(d, pos, 2);
                pos += 2;
                continue;
            }

            if (pos + 4 > d.Length) return null;
            int length = (d[pos + 2] << 8) | d[pos + 3];
            int end = pos + 2 + length;
            if (length < 2 || end > d.Length) return null;

            // exif and xmp (e1), vendor data (e3 to ed), comments (fe)
            bool drop = marker == 0xE1 || (marker >= 0xE3 && marker <= 0xED) || marker == 0xFE;

            if (!drop)
            {
                output.Write(d, pos, end - pos);
            }
            else
            {
                hadMetadata = true;

                if (marker == 0xE1 && IsExif(d, pos + 4, end))
                {
                    var (orientation, hasGps) = ReadExif(d, pos + 10, end);
                    hadLocation |= hasGps;

                    // keep only the rotation so the photo is not shown sideways
                    if (orientation > 1 && !wroteOrientation)
                    {
                        WriteOrientationOnly(output, orientation);
                        wroteOrientation = true;
                    }
                }
            }

            pos = end;
        }

        return null;
    }

    private static StripResult? StripPng(byte[] d)
    {
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        if (d.Length < 8 || !d.AsSpan(0, 8).SequenceEqual(signature)) return null;

        var output = new MemoryStream(d.Length);
        output.Write(d, 0, 8);

        bool hadMetadata = false;
        bool hadLocation = false;
        int pos = 8;

        while (pos + 12 <= d.Length)
        {
            long length = ((long)d[pos] << 24) | ((long)d[pos + 1] << 16) | ((long)d[pos + 2] << 8) | d[pos + 3];
            if (length > d.Length) return null;

            int end = pos + 12 + (int)length;
            if (end > d.Length) return null;

            string type = Encoding.ASCII.GetString(d, pos + 4, 4);

            if (char.IsUpper(type[0]) || KeepPngChunks.Contains(type))
            {
                output.Write(d, pos, end - pos);
            }
            else
            {
                hadMetadata = true;
                if (type == "eXIf") hadLocation |= ReadExif(d, pos + 8, pos + 8 + (int)length).HasGps;
            }

            pos = end;
            if (type == "IEND") break;
        }

        return new StripResult(output.ToArray(), hadMetadata, hadLocation);
    }

    private static bool IsExif(byte[] d, int start, int end) =>
        end - start >= 6
        && d[start] == 0x45 && d[start + 1] == 0x78 && d[start + 2] == 0x69
        && d[start + 3] == 0x66 && d[start + 4] == 0x00 && d[start + 5] == 0x00;

    // returns the rotation tag (1 to 8) and whether a gps block exists
    private static (int Orientation, bool HasGps) ReadExif(byte[] d, int tiff, int end)
    {
        int orientation = 1;
        bool hasGps = false;

        try
        {
            if (tiff + 8 > end) return (1, false);

            bool little = d[tiff] == 0x49 && d[tiff + 1] == 0x49;
            if (!little && !(d[tiff] == 0x4D && d[tiff + 1] == 0x4D)) return (1, false);

            int U16(int p) => little ? d[p] | (d[p + 1] << 8) : (d[p] << 8) | d[p + 1];

            long U32(int p) => little
                ? (uint)(d[p] | (d[p + 1] << 8) | (d[p + 2] << 16) | (d[p + 3] << 24))
                : (uint)((d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3]);

            long ifd = U32(tiff + 4);
            long first = tiff + ifd;
            if (ifd <= 0 || first + 2 > end) return (1, false);

            int count = U16((int)first);
            for (int i = 0; i < count; i++)
            {
                int entry = (int)first + 2 + i * 12;
                if (entry + 12 > end) break;

                int tag = U16(entry);
                if (tag == 0x0112) orientation = U16(entry + 8);
                else if (tag == 0x8825) hasGps = true;
            }
        }
        catch (IndexOutOfRangeException)
        {
            // truncated block, use what was read
        }

        return (orientation is >= 1 and <= 8 ? orientation : 1, hasGps);
    }

    private static void WriteOrientationOnly(MemoryStream output, int orientation)
    {
        byte[] segment =
        {
            0xFF, 0xE1, 0x00, 0x22,
            0x45, 0x78, 0x69, 0x66, 0x00, 0x00,
            0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01,
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        };
        output.Write(segment, 0, segment.Length);
    }
}