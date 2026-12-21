import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { AlbumPhoto } from "../models/Album";
import { getAlbumPhotos } from "../services/AlbumService";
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
  });

  it("shows photos, back link and WhatsApp CTA", async () => {
    getAlbumPhotosMock.mockResolvedValue([photo(5), photo(6)]);

    renderAt("/albums/12");

    expect(await screen.findByRole("img", { name: "Foto 1 do Álbum 12" })).toHaveAttribute(
      "src",
      "http://api/api/photos/5/thumbnail",
    );
    expect(screen.getByRole("img", { name: "Foto 2 do Álbum 12" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Álbum 12" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "← Voltar aos álbuns" })).toHaveAttribute("href", "/albums");
    expect(
      screen.getByRole("link", { name: "Gostou deste trabalho? Fale comigo no WhatsApp" }),
    ).toHaveAttribute("href", "https://wa.me/5541988258888");
    expect(document.title).toBe("Álbum 12 — Syella Pinheiro");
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

    const portrait = await screen.findByRole("img", { name: "Foto 1 do Álbum 12" });
    const legacy = screen.getByRole("img", { name: "Foto 2 do Álbum 12" });
    expect(portrait).toHaveAttribute("width", "1365");
    expect(portrait).toHaveAttribute("height", "2048");
    expect(portrait).not.toHaveClass("photo-legacy");
    expect(legacy).toHaveClass("photo-legacy");
  });
});
