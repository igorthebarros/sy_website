using System.Text;
using Infrastructure.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Metadata.Profiles.Icc;
using SixLabors.ImageSharp.Metadata.Profiles.Xmp;
using SixLabors.ImageSharp.PixelFormats;

namespace Tests;

public class ImageSharpPhotoProcessorTests
{
    private readonly ImageSharpPhotoProcessor _processor = new();

    private static byte[] Jpeg(int width, int height, Action<Image<Rgba32>>? configure = null)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(120, 80, 40));
        configure?.Invoke(image);
        using var output = new MemoryStream();
        image.Save(output, new JpegEncoder());
        return output.ToArray();
    }

    /// <summary>A minimal valid ICC v4 display profile: header + one 'wtpt' (D50 white point) tag.</summary>
    private static byte[] MinimalIccProfile()
    {
        var bytes = new byte[164];
        void Ascii(int offset, string text) => Encoding.ASCII.GetBytes(text).CopyTo(bytes, offset);
        void UInt32(int offset, uint value)
        {
            bytes[offset] = (byte)(value >> 24);
            bytes[offset + 1] = (byte)(value >> 16);
            bytes[offset + 2] = (byte)(value >> 8);
            bytes[offset + 3] = (byte)value;
        }

        UInt32(0, 164);                 // profile size
        UInt32(8, 0x04300000);          // version 4.3
        Ascii(12, "mntr");              // device class: display
        Ascii(16, "RGB ");              // colour space
        Ascii(20, "XYZ ");              // profile connection space
        Ascii(36, "acsp");              // file signature
        UInt32(68, 0x0000F6D6);         // illuminant X (D50)
        UInt32(72, 0x00010000);         // illuminant Y
        UInt32(76, 0x0000D32D);         // illuminant Z
        UInt32(128, 1);                 // tag count
        Ascii(132, "wtpt");             // tag signature
        UInt32(136, 144);               // tag offset
        UInt32(140, 20);                // tag size
        Ascii(144, "XYZ ");             // XYZ type, 4 reserved bytes, then X Y Z
        UInt32(152, 0x0000F6D6);
        UInt32(156, 0x00010000);
        UInt32(160, 0x0000D32D);
        return bytes;
    }

    private static Size SizeOf(byte[] jpeg)
    {
        var info = Image.Identify(jpeg);
        return new Size(info.Width, info.Height);
    }

    [Fact]
    public void LargeImage_IsReducedToMaxSizes()
    {
        var result = _processor.Process(Jpeg(4000, 3000));

        Assert.Equal(new Size(2048, 1536), SizeOf(result.Display));
        Assert.Equal(new Size(600, 450), SizeOf(result.Thumbnail));
        Assert.Equal(2048, result.Width);
        Assert.Equal(1536, result.Height);
    }

    [Fact]
    public void Panorama_KeepsAspectRatio()
    {
        var result = _processor.Process(Jpeg(8000, 1000));

        Assert.Equal(new Size(2048, 256), SizeOf(result.Display));
        Assert.Equal(new Size(600, 75), SizeOf(result.Thumbnail));
    }

    [Fact]
    public void SmallImage_IsNotUpscaled()
    {
        var result = _processor.Process(Jpeg(300, 200));

        Assert.Equal(new Size(300, 200), SizeOf(result.Display));
        Assert.Equal(new Size(300, 200), SizeOf(result.Thumbnail));
    }

    [Fact]
    public void ExifOrientation_IsApplied()
    {
        var input = Jpeg(400, 200, image =>
        {
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.Orientation, (ushort)6);
            image.Metadata.ExifProfile = exif;
        });

        var result = _processor.Process(input);

        Assert.Equal(new Size(200, 400), SizeOf(result.Display));
        Assert.Null(Image.Identify(result.Display).Metadata.ExifProfile);
    }

    [Fact]
    public void PersonalMetadata_IsRemoved_IccIsKept()
    {
        var input = Jpeg(100, 80, image =>
        {
            var exif = new ExifProfile();
            exif.SetValue(
                ExifTag.GPSLatitude,
                new[] { new Rational(25, 1), new Rational(26, 1), new Rational(0, 1) });
            image.Metadata.ExifProfile = exif;
            image.Metadata.XmpProfile = new XmpProfile(Encoding.UTF8.GetBytes(
                "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"/></x:xmpmeta>"));
            image.Metadata.IccProfile = new IccProfile(MinimalIccProfile());
        });
        Assert.NotNull(Image.Identify(input).Metadata.ExifProfile);

        var result = _processor.Process(input);

        foreach (var output in new[] { result.Display, result.Thumbnail })
        {
            var metadata = Image.Identify(output).Metadata;
            Assert.Null(metadata.ExifProfile);
            Assert.Null(metadata.XmpProfile);
            Assert.NotNull(metadata.IccProfile);
        }
    }

    [Fact]
    public void TransparentPng_BecomesWhiteJpeg()
    {
        byte[] png;
        using (var image = new Image<Rgba32>(10, 10, new Rgba32(0, 0, 0, 0)))
        using (var output = new MemoryStream())
        {
            image.Save(output, new PngEncoder());
            png = output.ToArray();
        }

        var result = _processor.Process(png);

        Assert.IsType<JpegFormat>(Image.DetectFormat(result.Display));
        using var decoded = Image.Load<Rgb24>(result.Display);
        var pixel = decoded[5, 5];
        Assert.True(pixel.R >= 250 && pixel.G >= 250 && pixel.B >= 250, $"pixel was {pixel}");
    }

    [Fact]
    public void GarbageBytes_Throw()
    {
        Assert.Throws<PhotoProcessingException>(() => _processor.Process(new byte[] { 1, 2, 3 }));
    }

    [Fact]
    public void TooManyPixels_Throws()
    {
        var processor = new ImageSharpPhotoProcessor(maxPixels: 10_000);

        Assert.Throws<PhotoProcessingException>(() => processor.Process(Jpeg(200, 200)));
    }
}
