using System.Text;
using SkiaSharp;

namespace Tests;

/// <summary>Builds and inspects small test images with SkiaSharp (no other image library).</summary>
public static class TestImages
{
    public static byte[] Jpeg(int width, int height, SKColorSpace? colorSpace = null) =>
        Encode(width, height, new SKColor(200, 150, 100), SKEncodedImageFormat.Jpeg, colorSpace);

    public static byte[] TransparentPng(int width, int height) =>
        Encode(width, height, SKColors.Transparent, SKEncodedImageFormat.Png, null);

    public static byte[] Png(int width, int height) =>
        Encode(width, height, new SKColor(30, 60, 90), SKEncodedImageFormat.Png, null);

    private static byte[] Encode(int width, int height, SKColor color, SKEncodedImageFormat format, SKColorSpace? colorSpace)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace);
        using var bitmap = new SKBitmap(info);
        bitmap.Erase(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    /// <summary>A JPEG whose left half is red and right half is blue.</summary>
    public static byte[] TwoColorJpeg(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            using var red = new SKPaint { Color = SKColors.Red };
            using var blue = new SKPaint { Color = SKColors.Blue };
            canvas.DrawRect(0, 0, width / 2f, height, red);
            canvas.DrawRect(width / 2f, 0, width / 2f, height, blue);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        return data.ToArray();
    }

    /// <summary>Raw stored dimensions (ignores any EXIF orientation).</summary>
    public static SKSizeI Size(byte[] encoded)
    {
        using var data = SKData.CreateCopy(encoded);
        using var codec = SKCodec.Create(data) ?? throw new InvalidOperationException("Not an image.");
        return new SKSizeI(codec.Info.Width, codec.Info.Height);
    }

    public static bool IsJpeg(byte[] encoded) => encoded.Length > 2 && encoded[0] == 0xFF && encoded[1] == 0xD8;

    public static bool Contains(byte[] haystack, string ascii)
    {
        var needle = Encoding.ASCII.GetBytes(ascii);
        return haystack.AsSpan().IndexOf(needle) >= 0;
    }

    public static SKColor PixelAt(byte[] encoded, int x, int y)
    {
        using var bitmap = SKBitmap.Decode(encoded);
        return bitmap.GetPixel(x, y);
    }

    /// <summary>Inserts a big-endian EXIF APP1 segment with an Orientation tag and GPS latitude 25°26'N.</summary>
    public static byte[] WithExif(byte[] jpeg, ushort orientation)
    {
        var tiff = new List<byte>();
        void U16(int v) { tiff.Add((byte)(v >> 8)); tiff.Add((byte)v); }
        void U32(long v) { tiff.Add((byte)(v >> 24)); tiff.Add((byte)(v >> 16)); tiff.Add((byte)(v >> 8)); tiff.Add((byte)v); }

        // Header: "MM", 42, IFD0 at offset 8.
        tiff.AddRange("MM"u8.ToArray());
        U16(42);
        U32(8);

        // IFD0 (offset 8): Orientation + GPS IFD pointer -> 2 + 2*12 + 4 = 30 bytes, GPS IFD at 38.
        U16(2);
        U16(0x0112); U16(3); U32(1); U16(orientation); U16(0);
        U16(0x8825); U16(4); U32(1); U32(38);
        U32(0);

        // GPS IFD (offset 38): LatitudeRef "N" + Latitude (3 rationals at offset 68).
        U16(2);
        U16(0x0001); U16(2); U32(2); tiff.Add((byte)'N'); tiff.Add(0); U16(0);
        U16(0x0002); U16(5); U32(3); U32(68);
        U32(0);

        // Rational data (offset 68): 25/1, 26/1, 0/1.
        U32(25); U32(1); U32(26); U32(1); U32(0); U32(1);

        var payload = "Exif\0\0"u8.ToArray().Concat(tiff).ToArray();
        return InsertSegment(jpeg, 0xE1, payload);
    }

    /// <summary>Inserts an XMP APP1 segment carrying a creator name.</summary>
    public static byte[] WithXmp(byte[] jpeg)
    {
        var xml = "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">"
                + "<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\" dc:creator=\"Client Name\"/></rdf:RDF></x:xmpmeta>";
        var payload = Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0" + xml);
        return InsertSegment(jpeg, 0xE1, payload);
    }

    /// <summary>Inserts a Photoshop APP13 segment with an IPTC by-line (author) record.</summary>
    public static byte[] WithIptc(byte[] jpeg)
    {
        var author = Encoding.ASCII.GetBytes("Client Name");
        // IPTC record 2, dataset 80 (By-line): 0x1C 0x02 0x50 + 2-byte length + value.
        var iptc = new List<byte> { 0x1C, 0x02, 0x50, (byte)(author.Length >> 8), (byte)author.Length };
        iptc.AddRange(author);
        if (iptc.Count % 2 == 1) iptc.Add(0);

        var resource = new List<byte>();
        resource.AddRange("8BIM"u8.ToArray());
        resource.AddRange(new byte[] { 0x04, 0x04, 0x00, 0x00 }); // IPTC-NAA resource, empty Pascal name (padded)
        resource.AddRange(new[] { (byte)(iptc.Count >> 24), (byte)(iptc.Count >> 16), (byte)(iptc.Count >> 8), (byte)iptc.Count });
        resource.AddRange(iptc);

        var payload = "Photoshop 3.0\0"u8.ToArray().Concat(resource).ToArray();
        return InsertSegment(jpeg, 0xED, payload);
    }

    private static byte[] InsertSegment(byte[] jpeg, byte marker, byte[] payload)
    {
        var length = payload.Length + 2;
        var segment = new byte[] { 0xFF, marker, (byte)(length >> 8), (byte)length }.Concat(payload);
        return jpeg.Take(2).Concat(segment).Concat(jpeg.Skip(2)).ToArray();
    }
}
