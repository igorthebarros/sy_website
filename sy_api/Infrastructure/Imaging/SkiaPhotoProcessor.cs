using SkiaSharp;

namespace Infrastructure.Imaging
{
    /// <summary>
    /// SkiaSharp (MIT) implementation. Decodes at the smallest scale that still covers the display
    /// size, applies the EXIF orientation, flattens transparency onto white and re-encodes as JPEG.
    /// Re-encoding writes no EXIF/IPTC/XMP, so personal metadata (GPS, camera, author) is dropped;
    /// the colour space is kept and written back as an ICC profile.
    /// </summary>
    public sealed class SkiaPhotoProcessor : IPhotoProcessor
    {
        public const int DisplayMaxSize = 2048;
        public const int ThumbnailMaxSize = 600;
        public const int DisplayQuality = 85;
        public const int ThumbnailQuality = 80;
        public const long MaxPixels = 100_000_000L;

        private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

        private readonly long _maxPixels;

        public SkiaPhotoProcessor(long maxPixels = MaxPixels)
        {
            _maxPixels = maxPixels;
        }

        public ProcessedPhoto Process(byte[] input)
        {
            using var data = SKData.CreateCopy(input);
            using var codec = SKCodec.Create(data)
                ?? throw new PhotoProcessingException("The upload is not a supported image.");

            // Check the declared size before decoding, to refuse decompression bombs.
            var source = codec.Info;
            if ((long)source.Width * source.Height > _maxPixels)
            {
                throw new PhotoProcessingException(
                    $"Image is {source.Width}x{source.Height}, above the {_maxPixels} pixel limit.");
            }

            using var decoded = Decode(codec);
            using var oriented = Orient(decoded, codec.EncodedOrigin);

            var (width, height) = Fit(oriented.Width, oriented.Height, DisplayMaxSize);
            using var display = Render(oriented, width, height);
            var (thumbWidth, thumbHeight) = Fit(display.Width, display.Height, ThumbnailMaxSize);
            using var thumbnail = Render(display, thumbWidth, thumbHeight);

            return new ProcessedPhoto(
                Encode(display, DisplayQuality),
                Encode(thumbnail, ThumbnailQuality),
                width,
                height);
        }

        /// <summary>
        /// The smallest size the codec can decode to (e.g. JPEG at 1/2, 1/4, 1/8) whose longer side still
        /// covers <paramref name="target"/>. Keeps memory proportional to the output, not to the original.
        /// </summary>
        public static SKSizeI ChooseDecodeSize(SKCodec codec, int target)
        {
            var full = new SKSizeI(codec.Info.Width, codec.Info.Height);
            var best = full;

            foreach (var scale in new[] { 0.5f, 0.25f, 0.125f })
            {
                var scaled = codec.GetScaledDimensions(scale);
                if (Math.Max(scaled.Width, scaled.Height) >= target &&
                    scaled.Width * (long)scaled.Height < best.Width * (long)best.Height)
                {
                    best = scaled;
                }
            }

            return best;
        }

        private static SKBitmap Decode(SKCodec codec)
        {
            var size = ChooseDecodeSize(codec, DisplayMaxSize);
            var info = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul, codec.Info.ColorSpace);
            var bitmap = new SKBitmap(info);

            // Only the first frame is decoded (animated WebP/GIF/APNG stay one image).
            var result = codec.GetPixels(info, bitmap.GetPixels());
            if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            {
                bitmap.Dispose();
                throw new PhotoProcessingException($"The image could not be decoded ({result}).");
            }

            return bitmap;
        }

        /// <summary>Applies the EXIF orientation and flattens transparency onto white.</summary>
        private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
        {
            float w = source.Width, h = source.Height;
            var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

            // Maps source pixels into the upright image (x' = scaleX*x + skewX*y + transX, ...).
            var matrix = origin switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
                SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
                _ => SKMatrix.Identity,
            };

            var info = source.Info.WithSize(swap ? source.Height : source.Width, swap ? source.Width : source.Height);
            var upright = new SKBitmap(info);
            using var canvas = new SKCanvas(upright);
            canvas.Clear(SKColors.White);
            canvas.SetMatrix(matrix);
            using var image = SKImage.FromBitmap(source);
            canvas.DrawImage(image, 0, 0);
            return upright;
        }

        private static SKBitmap Render(SKBitmap source, int width, int height)
        {
            if (width == source.Width && height == source.Height)
            {
                return source.Copy();
            }

            var resized = new SKBitmap(source.Info.WithSize(width, height));
            using var canvas = new SKCanvas(resized);
            canvas.Clear(SKColors.White);
            using var image = SKImage.FromBitmap(source);
            canvas.DrawImage(image, new SKRect(0, 0, width, height), Sampling);
            return resized;
        }

        /// <summary>Fits within a square of <paramref name="maxSize"/> without upscaling.</summary>
        private static (int Width, int Height) Fit(int width, int height, int maxSize)
        {
            var longest = Math.Max(width, height);
            if (longest <= maxSize)
            {
                return (width, height);
            }

            var scale = (double)maxSize / longest;
            return (
                Math.Max(1, (int)Math.Round(width * scale, MidpointRounding.AwayFromZero)),
                Math.Max(1, (int)Math.Round(height * scale, MidpointRounding.AwayFromZero)));
        }

        private static byte[] Encode(SKBitmap bitmap, int quality)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, quality)
                ?? throw new PhotoProcessingException("The image could not be encoded as JPEG.");
            return encoded.ToArray();
        }
    }
}
