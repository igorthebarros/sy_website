namespace Infrastructure.Imaging
{
    /// <summary>The two public variants of a photo. <see cref="Width"/>/<see cref="Height"/> are the display size.</summary>
    public sealed record ProcessedPhoto(byte[] Display, byte[] Thumbnail, int Width, int Height);

    /// <summary>
    /// Turns an uploaded image into the variants the site serves. The original is never kept:
    /// variants are reduced, oriented, and stripped of personal metadata.
    /// </summary>
    public interface IPhotoProcessor
    {
        /// <exception cref="PhotoProcessingException">The input is not a supported image or is too large.</exception>
        ProcessedPhoto Process(byte[] input);
    }

    public sealed class PhotoProcessingException : Exception
    {
        public PhotoProcessingException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
