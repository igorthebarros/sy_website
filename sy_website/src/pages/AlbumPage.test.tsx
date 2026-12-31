import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { Album, AlbumPhoto } from "../models/Album";
import { getAlbumPhotos, getAlbums } from "../services/AlbumService";
import AlbumPage from "./AlbumPage";

vi.mock("../services/AlbumService", () => ({
  getAlbums: vi.fn(),
  getAlbumPhotos: vi.fn(),
}));

const getAlbumPhotosMock = vi.mocked(getAlbumPhotos);

function photo(id: number): AlbumPhoto {
  return {
    id,
    url: `http://api/api/photos/${id}/content`,
    thumbnailUrl: `http://api/api/photos/${id}/thumbnail`,
    width: 2048,
    height: 1365,
    uploadedAt: "2026-12-21T14:00:00Z",
  };
}

function album(id: number, name: string, metadata: Partial<Album> = {}): Album {
  return {
    id,
    name,
    createdAt: "2026-12-21T14:00:00Z",
    photoCount: 1,
    coverPhotoUrl: "http://api/c",
    ...metadata,
  };
}

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/albums/:id" element={<AlbumPage />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("AlbumPage", () => {
  afterEach(() => {
    getAlbumPhotosMock.mockReset();
    vi.mocked(getAlbums).mockReset();
  });

  it("shows photos, back link and WhatsApp CTA", async () => {
    getAlbumPhotosMock.mockResolvedValue([photo(5), photo(6)]);
    vi.mocked(getAlbums).mockResolvedValue([album(12, "Pexels")]);

    renderAt("/albums/12");

    expect(await screen.findByRole("img", { name: "Foto 1 do álbum Pexels" })).toHaveAttribute(
      "src",
      "http://api/api/photos/5/thumbnail",
    );
    expect(screen.getByRole("img", { name: "Foto 2 do álbum Pexels" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Pexels" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "← Voltar aos álbuns" })).toHaveAttribute("href", "/albums");
    expect(
      screen.getByRole("link", { name: "Gostou deste trabalho? Fale comigo no WhatsApp" }),
    ).toHaveAttribute("href", "https://wa.me/5541988258888");
    expect(document.title).toBe("Pexels — Syella Pinheiro");
    expect(getAlbumPhotosMock).toHaveBeenCalledWith(12);
  });

  it("shows not found when the API returns null", async () => {
    getAlbumPhotosMock.mockResolvedValue(null);

    renderAt("/albums/99");

    expect(await screen.findByText("Álbum não encontrado")).toBeInTheDocument();
  });

  it("shows not found for /albums/abc without calling the API", async () => {
    renderAt("/albums/abc");

    expect(await screen.findByText("Álbum não encontrado")).toBeInTheDocument();
    expect(getAlbumPhotosMock).not.toHaveBeenCalled();
  });

  it("shows an error message when loading fails", async () => {
    getAlbumPhotosMock.mockRejectedValue(new Error("offline"));

    renderAt("/albums/12");

    expect(await screen.findByText("Não foi possível carregar o álbum agora.")).toBeInTheDocument();
  });
  it("keeps each photo's own proportions and only crops legacy photos without a size", async () => {
    getAlbumPhotosMock.mockResolvedValue([
      { ...photo(5), width: 1365, height: 2048 },
      { ...photo(6), width: null, height: null },
    ]);

    renderAt("/albums/12");

    const portrait = await screen.findByRole("img", { name: "Foto 1 do álbum Álbum 12" });
    const legacy = screen.getByRole("img", { name: "Foto 2 do álbum Álbum 12" });
    expect(portrait).toHaveAttribute("width", "1365");
    expect(portrait).toHaveAttribute("height", "2048");
    expect(portrait).not.toHaveClass("photo-legacy");
    expect(legacy).toHaveClass("photo-legacy");
  });
  it("shows the same date as the album card (album creation, not first upload)", async () => {
    getAlbumPhotosMock.mockResolvedValue([{ ...photo(5), uploadedAt: "2026-12-23T14:00:00Z" }]);
    vi.mocked(getAlbums).mockResolvedValue([album(12, "Pexels")]);

    renderAt("/albums/12");

    expect(await screen.findByText(/21 de dezembro de 2026/)).toBeInTheDocument();
    expect(screen.queryByText(/23 de dezembro de 2026/)).not.toBeInTheDocument();
  });

  it("sets the page title on the not-found state", async () => {
    getAlbumPhotosMock.mockResolvedValue(null);
    document.title = "Álbum 7 — Syella Pinheiro";

    renderAt("/albums/99");

    await screen.findByText("Álbum não encontrado");
    expect(document.title).toBe("Álbum não encontrado — Syella Pinheiro");
    expect(document.head.querySelector('meta[name="robots"]')).toHaveAttribute(
      "content",
      "noindex,follow",
    );
  });

  it.each(["0x10", "1e3", "12abc", "-3", "0"])("treats /albums/%s as not found without calling the API", async (raw) => {
    renderAt(`/albums/${raw}`);

    expect(await screen.findByText("Álbum não encontrado")).toBeInTheDocument();
    expect(getAlbumPhotosMock).not.toHaveBeenCalled();
  });
  it("each photo can be opened with the keyboard", async () => {
    getAlbumPhotosMock.mockResolvedValue([photo(5)]);

    renderAt("/albums/12");

    const button = await screen.findByRole("button", { name: "Ampliar foto 1 de Álbum 12" });
    expect(button.tagName).toBe("BUTTON");
    expect(button).toContainElement(screen.getByRole("img", { name: "Foto 1 do álbum Álbum 12" }));
  });

  it("shows the photos without waiting for the album list", async () => {
    getAlbumPhotosMock.mockResolvedValue([photo(5)]);
    vi.mocked(getAlbums).mockReturnValue(new Promise(() => {})); // never settles

    renderAt("/albums/12");

    expect(await screen.findByRole("img", { name: "Foto 1 do álbum Álbum 12" })).toBeInTheDocument();
    expect(screen.getByText("1 foto")).toBeInTheDocument();
  });

  it("renders album and photo metadata visibly and in page metadata", async () => {
    getAlbumPhotosMock.mockResolvedValue([
      { ...photo(5), altText: "Retrato ao ar livre", caption: "Uma tarde de verão." },
    ]);
    vi.mocked(getAlbums).mockResolvedValue([
      album(12, "Pexels", {
        description: "Um ensaio cheio de luz natural.",
        location: "Curitiba",
      }),
    ]);

    renderAt("/albums/12");

    expect(await screen.findByText("Um ensaio cheio de luz natural.")).toBeInTheDocument();
    expect(await screen.findByText("Uma tarde de verão.")).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Retrato ao ar livre" })).toBeInTheDocument();
    expect(document.title).toBe("Pexels — Fotografia em Curitiba | Syella Pinheiro");
    expect(document.head.querySelector('meta[name="description"]')).toHaveAttribute(
      "content",
      "Um ensaio cheio de luz natural.",
    );
    expect(document.head.querySelector('meta[property="og:image"]')).toHaveAttribute(
      "content",
      "http://api/c",
    );
    expect(document.head.querySelector('link[rel="canonical"]')).toHaveAttribute(
      "href",
      `${window.location.origin}/albums/12`,
    );
  });
});
