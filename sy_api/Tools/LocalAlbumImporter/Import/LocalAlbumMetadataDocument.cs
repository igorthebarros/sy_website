namespace LocalAlbumImporter.Import;

public sealed class LocalAlbumMetadataDocument
{
    public List<LocalAlbumMetadata> Albums { get; init; } = [];
}

public sealed class LocalAlbumMetadata
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Location { get; init; }
    public List<LocalPhotoMetadata> Photos { get; init; } = [];
}

public sealed class LocalPhotoMetadata
{
    public string FileName { get; init; } = string.Empty;
    public string? AltText { get; init; }
    public string? Caption { get; init; }
}
