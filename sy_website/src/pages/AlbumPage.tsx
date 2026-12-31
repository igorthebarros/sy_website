import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { PhotoProvider, PhotoView } from "react-photo-view";
import "react-photo-view/dist/react-photo-view.css";
import WhatsAppCta from "../components/whatsapp/WhatsAppCta";
import type { Album, AlbumPhoto } from "../models/Album";
import { getAlbumPhotos, getAlbums } from "../services/AlbumService";
import { formatAlbumDate, formatPhotoCount } from "../utils/format";
import { usePageMetadata } from "../utils/pageMetadata";
import "./Pages.css";

type State =
  | { status: "loading" }
  | { status: "loaded"; photos: AlbumPhoto[] }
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
  // Album metadata arrives independently, so a slow album list never holds back the photos.
  const [albumInfo, setAlbumInfo] = useState<{
    albumId: number;
    name: string;
    createdAt: string | null;
    description: string | null;
    location: string | null;
    coverPhotoUrl: string | null;
  } | null>(null);
  const currentAlbumInfo = albumInfo?.albumId === albumId ? albumInfo : null;
  const albumName = currentAlbumInfo?.name ?? (albumId === null ? "" : `Álbum ${albumId}`);
  const createdAt = currentAlbumInfo?.createdAt ?? null;
  const description = currentAlbumInfo?.description
    ?? `Galeria de fotografias do álbum ${albumName}, por Syella Pinheiro.`;
  const title = currentAlbumInfo?.location
    ? `${albumName} — Fotografia em ${currentAlbumInfo.location} | Syella Pinheiro`
    : `${albumName} — Syella Pinheiro`;
  const notFound = albumId === null || state.status === "not-found";

  usePageMetadata({
    title: notFound ? "Álbum não encontrado — Syella Pinheiro" : title,
    description: notFound ? "Este álbum não está disponível." : description,
    imageUrl: currentAlbumInfo?.coverPhotoUrl,
    noindex: notFound,
  });

  useEffect(() => {
    if (albumId === null) {
      return;
    }

    let active = true;

    Promise.resolve()
      .then(() => getAlbums())
      .then((albums: Album[]) => {
        if (!active) return;
        const album = albums.find((item) => item.id === albumId);
        if (album) {
          setAlbumInfo({
            albumId,
            name: album.name,
            createdAt: album.createdAt,
            description: album.description ?? null,
            location: album.location ?? null,
            coverPhotoUrl: album.coverPhotoUrl,
          });
        }
      })
      .catch(() => {
        // Keep the numeric fallback title and omit the date when metadata is unavailable.
      });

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

  if (notFound) {
    return (
      <main className="section page">
        <h1 className="page-title">Álbum não encontrado</h1>
        <Link to="/" className="page-back">← Voltar ao início</Link>
      </main>
    );
  }

  return (
    <main className="section page">
      <Link to="/albums" className="page-back">← Voltar aos álbuns</Link>
      <h1 className="page-title">{albumName}</h1>
      {currentAlbumInfo?.description && (
        <p className="album-description">{currentAlbumInfo.description}</p>
      )}

      {state.status === "loading" && <p className="center">Carregando fotos…</p>}

      {state.status === "error" && (
        <p className="center error">Não foi possível carregar o álbum agora.</p>
      )}

      {state.status === "loaded" && (
        <>
          {state.photos.length > 0 && (
            <p className="page-subtitle">
              {createdAt && <>{formatAlbumDate(createdAt)} • </>}
              {currentAlbumInfo?.location && <>{currentAlbumInfo.location} • </>}
              {formatPhotoCount(state.photos.length)}
            </p>
          )}

          <PhotoProvider>
            <div className="photo-grid">
              {state.photos.map((photo, index) => (
                <figure key={photo.id} className="photo-item">
                  <PhotoView src={photo.url}>
                    <button
                      type="button"
                      className="photo-button"
                      aria-label={`Ampliar foto ${index + 1} de ${albumName}`}
                    >
                      <img
                        src={photo.thumbnailUrl}
                        alt={photo.altText || `Foto ${index + 1} do álbum ${albumName}`}
                        loading="lazy"
                        width={photo.width ?? undefined}
                        height={photo.height ?? undefined}
                        className={photo.width && photo.height ? undefined : "photo-legacy"}
                      />
                    </button>
                  </PhotoView>
                  {photo.caption && <figcaption>{photo.caption}</figcaption>}
                </figure>
              ))}
            </div>
          </PhotoProvider>

          <WhatsAppCta />
        </>
      )}
    </main>
  );
}
