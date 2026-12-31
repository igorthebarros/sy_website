import { apiUrl } from "../config";
import type { Album, AlbumPhoto } from "../models/Album";

const ALBUM_CACHE_TTL_MS = 30_000;

type CacheEntry<T> = {
  value: T;
  expiresAt: number;
};

let albumListCache: CacheEntry<Album[]> | undefined;
let albumListRequest: Promise<Album[]> | undefined;
const albumPhotosCache = new Map<number, CacheEntry<AlbumPhoto[]>>();
const albumPhotosRequests = new Map<number, Promise<AlbumPhoto[] | null>>();
let cacheGeneration = 0;

export function clearAlbumServiceCache(): void {
  cacheGeneration++;
  albumListCache = undefined;
  albumListRequest = undefined;
  albumPhotosCache.clear();
  albumPhotosRequests.clear();
}

export function getAlbums(): Promise<Album[]> {
  if (albumListCache && albumListCache.expiresAt > Date.now()) {
    return Promise.resolve(albumListCache.value);
  }

  if (albumListRequest) {
    return albumListRequest;
  }

  const generation = cacheGeneration;
  const request = fetchAlbums().then((albums) => {
    if (generation === cacheGeneration) {
      albumListCache = { value: albums, expiresAt: Date.now() + ALBUM_CACHE_TTL_MS };
    }
    return albums;
  });
  albumListRequest = request;
  void request.then(
    () => {
      if (albumListRequest === request) albumListRequest = undefined;
    },
    () => {
      if (albumListRequest === request) albumListRequest = undefined;
    },
  );

  return request;
}

async function fetchAlbums(): Promise<Album[]> {
  const response = await fetch(apiUrl("/api/albums"));

  if (!response.ok) {
    throw new Error(`Failed to load albums (${response.status})`);
  }

  const albums = (await response.json()) as Album[];
  return albums.map((album) => ({ ...album, coverPhotoUrl: apiUrl(album.coverPhotoUrl) }));
}

/** Returns null when the album does not exist or is not public. */
export function getAlbumPhotos(id: number): Promise<AlbumPhoto[] | null> {
  const cached = albumPhotosCache.get(id);
  if (cached && cached.expiresAt > Date.now()) {
    return Promise.resolve(cached.value);
  }

  if (cached) {
    albumPhotosCache.delete(id);
  }

  const pending = albumPhotosRequests.get(id);
  if (pending) {
    return pending;
  }

  const generation = cacheGeneration;
  const request = fetchAlbumPhotos(id).then((photos) => {
    if (photos !== null && generation === cacheGeneration) {
      albumPhotosCache.set(id, { value: photos, expiresAt: Date.now() + ALBUM_CACHE_TTL_MS });
    }
    return photos;
  });
  albumPhotosRequests.set(id, request);
  void request.then(
    () => {
      if (albumPhotosRequests.get(id) === request) albumPhotosRequests.delete(id);
    },
    () => {
      if (albumPhotosRequests.get(id) === request) albumPhotosRequests.delete(id);
    },
  );

  return request;
}

async function fetchAlbumPhotos(id: number): Promise<AlbumPhoto[] | null> {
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
