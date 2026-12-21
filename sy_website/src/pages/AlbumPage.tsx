import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { PhotoProvider, PhotoView } from "react-photo-view";
import "react-photo-view/dist/react-photo-view.css";
import WhatsAppCta from "../components/whatsapp/WhatsAppCta";
import type { AlbumPhoto } from "../models/Album";
import { getAlbumPhotos, getAlbums } from "../services/AlbumService";
import { formatAlbumDate, formatPhotoCount } from "../utils/format";
import "./Pages.css";

type State =
  | { status: "loading" }
  | { status: "loaded"; photos: AlbumPhoto[]; createdAt: string | null }
  | { status: "not-found" }
  | { status: "error" };

/** Only plain positive integers ("12"); rejects "0x10", "1e3", "12abc", "-3", "0". */
function parseAlbumId(raw: string | undefined): number | null {
  if (!raw || !/^[1-9]\d*$/.test(raw)) return null;
  const id = Number(raw);
  return Number.isSafeInteger(id) ? id : null;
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

    // The album list gives the same date the album card shows; the page still works without it.
    const albumDate = Promise.resolve()
      .then(() => getAlbums())
      .then((albums) => albums.find((album) => album.id === albumId)?.createdAt ?? null)
      .catch(() => null);

    Promise.all([getAlbumPhotos(albumId), albumDate])
      .then(([photos, createdAt]) => {
        if (!active) return;
        setResult({
          albumId,
          state: photos === null ? { status: "not-found" } : { status: "loaded", photos, createdAt },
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

  const notFound = albumId === null || state.status === "not-found";

  useEffect(() => {
    if (notFound) {
      document.title = "Álbum não encontrado — Syella Pinheiro";
    }
  }, [notFound]);

  if (notFound) {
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
              {state.createdAt && <>{formatAlbumDate(state.createdAt)} • </>}
              {formatPhotoCount(state.photos.length)}
            </p>
          )}

          <PhotoProvider>
            <div className="photo-grid">
              {state.photos.map((photo, index) => (
                <PhotoView key={photo.id} src={photo.url}>
                  {/* A button so the zoom also opens with the keyboard (Enter/Space). */}
                  <button
                    type="button"
                    className="photo-button"
                    aria-label={`Ampliar foto ${index + 1} do Álbum ${albumId}`}
                  >
                    <img
                      src={photo.thumbnailUrl}
                      alt={`Foto ${index + 1} do Álbum ${albumId}`}
                      loading="lazy"
                      width={photo.width ?? undefined}
                      height={photo.height ?? undefined}
                      className={photo.width && photo.height ? undefined : "photo-legacy"}
                    />
                  </button>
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
