using Infrastructure.Imaging;
using SkiaSharp;

namespace Tests;

public class SkiaPhotoProcessorTests
{
    private readonly SkiaPhotoProcessor _processor = new();

    [Fact]
    public void LargeImage_IsReducedToMaxSizes()
    {
        var result = _processor.Process(TestImages.Jpeg(4000, 3000));

        Assert.Equal(new SKSizeI(2048, 1536), TestImages.Size(result.Display));
        Assert.Equal(new SKSizeI(600, 450), TestImages.Size(result.Thumbnail));
        Assert.Equal(2048, result.Width);
        Assert.Equal(1536, result.Height);
    }

    [Fact]
    public void Panorama_KeepsAspectRatio()
    {
        var result = _processor.Process(TestImages.Jpeg(8000, 1000));

        Assert.Equal(new SKSizeI(2048, 256), TestImages.Size(result.Display));
        Assert.Equal(new SKSizeI(600, 75), TestImages.Size(result.Thumbnail));
    }

    [Fact]
    public void SmallImage_IsNotUpscaled()
    {
        var result = _processor.Process(TestImages.Jpeg(300, 200));

        Assert.Equal(new SKSizeI(300, 200), TestImages.Size(result.Display));
        Assert.Equal(new SKSizeI(300, 200), TestImages.Size(result.Thumbnail));
    }

    [Theory]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public void ExifOrientation_IsApplied(ushort orientation)
    {
        var input = TestImages.WithExif(TestImages.Jpeg(400, 200), orientation);

        var result = _processor.Process(input);

        Assert.Equal(new SKSizeI(200, 400), TestImages.Size(result.Display));
        Assert.Equal(200, result.Width);
        Assert.Equal(400, result.Height);
    }

    [Theory]
    [InlineData((ushort)6, true)]   // rotate 90° clockwise: the left half ends up on top
    [InlineData((ushort)8, false)]  // rotate 90° counter-clockwise: the left half ends up at the bottom
    public void ExifOrientation_RotatesInTheRightDirection(ushort orientation, bool redOnTop)
    {
        var input = TestImages.WithExif(TestImages.TwoColorJpeg(400, 200), orientation);

        var result = _processor.Process(input);

        var top = TestImages.PixelAt(result.Display, 100, 50);
        var bottom = TestImages.PixelAt(result.Display, 100, 350);
        var (expectedTop, expectedBottom) = redOnTop ? ("red", "blue") : ("blue", "red");
        Assert.Equal(expectedTop, Dominant(top));
        Assert.Equal(expectedBottom, Dominant(bottom));
    }

    private static string Dominant(SKColor c) => c.Red > c.Blue ? "red" : "blue";

    [Fact]
    public void PersonalMetadata_IsRemoved()
    {
        var input = TestImages.WithIptc(TestImages.WithXmp(TestImages.WithExif(TestImages.Jpeg(100, 80), orientation: 1)));
        Assert.True(TestImages.Contains(input, "Exif"));
        Assert.True(TestImages.Contains(input, "ns.adobe.com/xap"));
        Assert.True(TestImages.Contains(input, "Photoshop 3.0"));

        var result = _processor.Process(input);

        foreach (var output in new[] { result.Display, result.Thumbnail })
        {
            Assert.False(TestImages.Contains(output, "Exif"), "EXIF (incl. GPS) must be removed");
            Assert.False(TestImages.Contains(output, "ns.adobe.com/xap"), "XMP must be removed");
            Assert.False(TestImages.Contains(output, "Photoshop 3.0"), "IPTC must be removed");
            Assert.False(TestImages.Contains(output, "Client Name"), "XMP/IPTC author must be removed");
        }
    }

    [Fact]
    public void ColorProfile_IsKept()
    {
        var displayP3 = SKColorSpace.CreateRgb(SKColorSpaceTransferFn.Srgb, SKColorSpaceXyz.DisplayP3);
        var input = TestImages.Jpeg(100, 80, displayP3);
        Assert.True(TestImages.Contains(input, "ICC_PROFILE"));

        var result = _processor.Process(input);

        Assert.True(TestImages.Contains(result.Display, "ICC_PROFILE"));
        Assert.True(TestImages.Contains(result.Thumbnail, "ICC_PROFILE"));
    }

    [Fact]
    public void TransparentPng_BecomesWhiteJpeg()
    {
        var result = _processor.Process(TestImages.TransparentPng(10, 10));

        Assert.True(TestImages.IsJpeg(result.Display));
        var pixel = TestImages.PixelAt(result.Display, 5, 5);
        Assert.True(pixel.Red >= 250 && pixel.Green >= 250 && pixel.Blue >= 250, $"pixel was {pixel}");
    }

    [Fact]
    public void GarbageBytes_Throw()
    {
        Assert.Throws<PhotoProcessingException>(() => _processor.Process(new byte[] { 1, 2, 3 }));
    }

    [Fact]
    public void TooManyPixels_Throws()
    {
        var processor = new SkiaPhotoProcessor(maxPixels: 10_000);

        Assert.Throws<PhotoProcessingException>(() => processor.Process(TestImages.Jpeg(200, 200)));
    }

    [Fact]
    public void LargeJpeg_IsDecodedAtReducedScale()
    {
        using var data = SKData.CreateCopy(TestImages.Jpeg(4096, 3072));
        using var codec = SKCodec.Create(data);

        var decodeSize = SkiaPhotoProcessor.ChooseDecodeSize(codec, SkiaPhotoProcessor.DisplayMaxSize);

        // Half resolution is still large enough for a 2048 px display; a full decode would be 4x the memory.
        Assert.Equal(new SKSizeI(2048, 1536), decodeSize);
    }
}
