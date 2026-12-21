import type { Album } from "../../models/Album";
import AlbumCard from "./AlbumCard";
import "./Albums.css";

export default function AlbumGrid({ albums }: { albums: Album[] }) {
  return (
    <div className="album-grid">
      {albums.map((album) => (
        <AlbumCard key={album.id} album={album} />
      ))}
    </div>
  );
}
