using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Infrastructure.Imaging
{
    public sealed class ImageSharpPhotoProcessor : IPhotoProcessor
    {
        public const int DisplayMaxSize = 2048;
        public const int ThumbnailMaxSize = 600;
        public const int DisplayQuality = 85;
        public const int ThumbnailQuality = 80;
        public const long MaxPixels = 100_000_000L;

        private readonly long _maxPixels;

        public ImageSharpPhotoProcessor(long maxPixels = MaxPixels)
        {
            _maxPixels = maxPixels;
        }

        public ProcessedPhoto Process(byte[] input)
        {
            try
            {
                // Check the declared size before decoding, to refuse decompression bombs.
                var info = Image.Identify(input);
                if ((long)info.Width * info.Height > _maxPixels)
                {
                    throw new PhotoProcessingException(
                        $"Image is {info.Width}x{info.Height}, above the {_maxPixels} pixel limit.");
                }

                using var image = Image.Load<Rgba32>(input);

                image.Mutate(x => x.AutoOrient().BackgroundColor(Color.White));

                // Personal data (camera, GPS, author) must never reach the public site.
                // The ICC colour profile stays so Adobe RGB / P3 photos keep their colours.
                image.Metadata.ExifProfile = null;
                image.Metadata.IptcProfile = null;
                image.Metadata.XmpProfile = null;

                var display = Encode(image, DisplayMaxSize, DisplayQuality, out var width, out var height);
                var thumbnail = Encode(image, ThumbnailMaxSize, ThumbnailQuality, out _, out _);

                return new ProcessedPhoto(display, thumbnail, width, height);
            }
            catch (PhotoProcessingException)
            {
                throw;
            }
            catch (Exception e) when (e is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
            {
                throw new PhotoProcessingException("The upload is not a supported image.", e);
            }
        }

        private static byte[] Encode(Image<Rgba32> source, int maxSize, int quality, out int width, out int height)
        {
            using var variant = source.Clone(x =>
            {
                if (source.Width > maxSize || source.Height > maxSize)
                {
                    x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(maxSize, maxSize) });
                }
            });

            width = variant.Width;
            height = variant.Height;

            using var output = new MemoryStream();
            variant.Save(output, new JpegEncoder { Quality = quality });
            return output.ToArray();
        }
    }
}
