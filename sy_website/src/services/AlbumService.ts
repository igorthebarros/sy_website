import { apiUrl } from "../config";
import type { Album, AlbumPhoto } from "../models/Album";

export async function getAlbums(): Promise<Album[]> {
  const response = await fetch(apiUrl("/api/albums"));

  if (!response.ok) {
    throw new Error(`Failed to load albums (${response.status})`);
  }

  const albums = (await response.json()) as Album[];
  return albums.map((album) => ({ ...album, coverPhotoUrl: apiUrl(album.coverPhotoUrl) }));
}

/** Returns null when the album does not exist or is not public. */
export async function getAlbumPhotos(id: number): Promise<AlbumPhoto[] | null> {
  const response = await fetch(apiUrl(`/api/albums/${id}/photos`));

  if (response.status === 404) {
    return null;
  }

  if (!response.ok) {
    throw new Error(`Failed to load album ${id} (${response.status})`);
  }

  const photos = (await response.json()) as AlbumPhoto[];
  return photos.map((photo) => ({
    ...photo,
    url: apiUrl(photo.url),
    thumbnailUrl: apiUrl(photo.thumbnailUrl),
  }));
}
