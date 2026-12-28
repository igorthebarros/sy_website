import { useEffect } from "react";
import { Link } from "react-router-dom";
import type { Album } from "../../models/Album";
import AlbumGrid from "./AlbumGrid";
import "./Albums.css";

const HOME_ALBUM_LIMIT = 6;

export default function AlbumsSection({
  albums,
  onSettled,
}: {
  albums: Album[] | null;
  onSettled?: () => void;
}) {
  useEffect(() => {
    if (albums !== null) {
      onSettled?.();
    }
  }, [albums, onSettled]);

  if (!albums || albums.length === 0) {
    return null;
  }

  return (
    <section id="albums" className="section albums-section fade-in">
      <div className="section-heading">
        <p className="eyebrow">HISTÓRIAS EM IMAGENS</p>
        <h2>Álbuns</h2>
      </div>

      <AlbumGrid albums={albums.slice(0, HOME_ALBUM_LIMIT)} />

      {albums.length > HOME_ALBUM_LIMIT && (
        <Link to="/albums" className="albums-see-all">
          Ver todos os álbuns
        </Link>
      )}
    </section>
  );
}
