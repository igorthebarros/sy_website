import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { Album } from "../../models/Album";
import { getAlbums } from "../../services/AlbumService";
import AlbumGrid from "./AlbumGrid";
import "./Albums.css";

const HOME_ALBUM_LIMIT = 6;

/**
 * Albums right after the Hero, so visitors see the work first.
 * Renders nothing while loading, on error, or when there are no public albums yet.
 */
export default function AlbumsSection() {
  const [albums, setAlbums] = useState<Album[] | null>(null);

  useEffect(() => {
    let active = true;

    getAlbums()
      .then((result) => {
        if (active) setAlbums(result);
      })
      .catch((error: unknown) => {
        console.error(error);
        if (active) setAlbums([]);
      });

    return () => {
      active = false;
    };
  }, []);

  if (!albums || albums.length === 0) {
    return null;
  }

  return (
    <section id="albums" className="section albums-section fade-in">
      <h2 className="gold">Álbuns</h2>

      <AlbumGrid albums={albums.slice(0, HOME_ALBUM_LIMIT)} />

      {albums.length > HOME_ALBUM_LIMIT && (
        <Link to="/albums" className="albums-see-all">
          Ver todos os álbuns
        </Link>
      )}
    </section>
  );
}
