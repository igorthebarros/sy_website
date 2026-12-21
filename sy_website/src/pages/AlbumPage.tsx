import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { PhotoProvider, PhotoView } from "react-photo-view";
import "react-photo-view/dist/react-photo-view.css";
import WhatsAppCta from "../components/whatsapp/WhatsAppCta";
import type { AlbumPhoto } from "../models/Album";
import { getAlbumPhotos } from "../services/AlbumService";
import { formatAlbumDate, formatPhotoCount } from "../utils/format";
import "./Pages.css";

type State =
  | { status: "loading" }
  | { status: "loaded"; photos: AlbumPhoto[] }
  | { status: "not-found" }
  | { status: "error" };

function parseAlbumId(raw: string | undefined): number | null {
  const id = Number(raw);
  return Number.isInteger(id) && id > 0 ? id : null;
}

export default function AlbumPage() {
  const { id: rawId } = useParams();
  const albumId = parseAlbumId(rawId);
  // The result remembers which album it belongs to; anything else is still loading.
  const [result, setResult] = useState<{ albumId: number; state: State } | null>(null);
  const state: State =
    result !== null && result.albumId === albumId ? result.state : { status: "loading" };

  useEffect(() => {
    if (albumId === null) {
      return;
    }

    document.title = `Álbum ${albumId} — Syella Pinheiro`;
    let active = true;

    getAlbumPhotos(albumId)
      .then((photos) => {
        if (!active) return;
        setResult({
          albumId,
          state: photos === null ? { status: "not-found" } : { status: "loaded", photos },
        });
      })
      .catch((error: unknown) => {
        console.error(error);
        if (active) setResult({ albumId, state: { status: "error" } });
      });

    return () => {
      active = false;
    };
  }, [albumId]);

  if (albumId === null || state.status === "not-found") {
    return (
      <main className="section page">
        <h1 className="gold page-title">Álbum não encontrado</h1>
        <Link to="/" className="page-back">← Voltar ao início</Link>
      </main>
    );
  }

  return (
    <main className="section page">
      <Link to="/albums" className="page-back">← Voltar aos álbuns</Link>
      <h1 className="gold page-title">Álbum {albumId}</h1>

      {state.status === "loading" && <p className="center">Carregando fotos…</p>}

      {state.status === "error" && (
        <p className="center error">Não foi possível carregar o álbum agora.</p>
      )}

      {state.status === "loaded" && (
        <>
          {state.photos.length > 0 && (
            <p className="page-subtitle">
              {formatAlbumDate(state.photos[0].uploadedAt)} • {formatPhotoCount(state.photos.length)}
            </p>
          )}

          <PhotoProvider>
            <div className="photo-grid">
              {state.photos.map((photo, index) => (
                <PhotoView key={photo.id} src={photo.url}>
                  <img
                    src={photo.thumbnailUrl}
                    alt={`Foto ${index + 1} do Álbum ${albumId}`}
                    loading="lazy"
                    width={photo.width ?? undefined}
                    height={photo.height ?? undefined}
                    className={photo.width && photo.height ? undefined : "photo-legacy"}
                  />
                </PhotoView>
              ))}
            </div>
          </PhotoProvider>

          <WhatsAppCta />
        </>
      )}
    </main>
  );
}
