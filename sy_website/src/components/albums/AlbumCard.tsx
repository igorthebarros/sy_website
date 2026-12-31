import { Link } from "react-router-dom";
import type { Album } from "../../models/Album";
import { formatAlbumDate, formatPhotoCount } from "../../utils/format";
import "./Albums.css";

export default function AlbumCard({ album }: { album: Album }) {
  return (
    <Link to={`/albums/${album.id}`} className="album-card">
      <div className="album-card-cover">
        <img
          src={album.coverPhotoUrl}
          alt={album.coverPhotoAltText || `Capa de ${album.name}`}
          loading="lazy"
        />
      </div>
      <div className="album-card-info">
        <h3>{album.name}</h3>
        <p className="album-card-meta">
          <span>{formatAlbumDate(album.createdAt)}</span>
          <span className="album-card-dot" aria-hidden="true">•</span>
          <span>{formatPhotoCount(album.photoCount)}</span>
        </p>
      </div>
    </Link>
  );
}
