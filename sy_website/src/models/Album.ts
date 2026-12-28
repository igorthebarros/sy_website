/** Public album. Its name is the title supplied with the Telegram /shoot command. */
export type Album = {
  id: number;
  name: string;
  /** ISO timestamp in UTC. */
  createdAt: string;
  photoCount: number;
  /** Absolute URL of the cover display image. */
  coverPhotoUrl: string;
};

export type AlbumPhoto = {
  id: number;
  /** Absolute URL of the display variant (used for zoom). */
  url: string;
  /** Absolute URL of the thumbnail (used in grids). */
  thumbnailUrl: string;
  /** Display size in pixels; null for photos stored before thumbnails existed. */
  width: number | null;
  height: number | null;
  /** ISO timestamp in UTC. */
  uploadedAt: string;
};
