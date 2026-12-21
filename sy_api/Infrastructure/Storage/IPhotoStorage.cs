namespace Infrastructure.Storage
{
    /// <summary>
    /// Stores photo files by a relative key such as "album/3f2c....jpg".
    /// Implementations must never read or write outside their own root.
    /// </summary>
    public interface IPhotoStorage
    {
        Task SaveAsync(string key, Stream content, CancellationToken ct = default);

        /// <returns>The file stream, or <c>null</c> when no file exists for the key.</returns>
        Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default);

        /// <summary>Deletes the file; does nothing when it does not exist.</summary>
        Task DeleteAsync(string key, CancellationToken ct = default);
    }
}
