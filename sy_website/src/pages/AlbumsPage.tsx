import { useEffect, useState } from "react";
import AlbumGrid from "../components/albums/AlbumGrid";
import type { Album } from "../models/Album";
import { getAlbums } from "../services/AlbumService";
import { usePageMetadata } from "../utils/pageMetadata";
import "./Pages.css";

type State =
  | { status: "loading" }
  | { status: "loaded"; albums: Album[] }
  | { status: "error" };

export default function AlbumsPage() {
  const [state, setState] = useState<State>({ status: "loading" });
  usePageMetadata({
    title: "Álbuns de fotografia | Syella Pinheiro",
    description: "Conheça os ensaios fotográficos de mulheres e famílias realizados por Syella Pinheiro.",
  });

  useEffect(() => {
    let active = true;

    getAlbums()
      .then((albums) => {
        if (active) setState({ status: "loaded", albums });
      })
      .catch((error: unknown) => {
        console.error(error);
        if (active) setState({ status: "error" });
      });

    return () => {
      active = false;
    };
  }, []);

  return (
    <main className="section page">
      <h1 className="page-title">Álbuns</h1>

      {state.status === "loading" && <p className="center">Carregando álbuns…</p>}

      {state.status === "error" && (
        <p className="center error">Não foi possível carregar os álbuns agora.</p>
      )}

      {state.status === "loaded" &&
        (state.albums.length === 0 ? (
          <p className="center">Novos álbuns em breve.</p>
        ) : (
          <AlbumGrid albums={state.albums} />
        ))}
    </main>
  );
}
