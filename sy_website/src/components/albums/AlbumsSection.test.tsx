import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { Album } from "../../models/Album";
import { getAlbums } from "../../services/AlbumService";
import AlbumCard from "./AlbumCard";
import AlbumsSection from "./AlbumsSection";

vi.mock("../../services/AlbumService", () => ({
  getAlbums: vi.fn(),
  getAlbumPhotos: vi.fn(),
}));

const getAlbumsMock = vi.mocked(getAlbums);

function album(id: number): Album {
  return {
    id,
    name: `Shoot ${id}`,
    createdAt: "2026-12-21T14:00:00Z",
    photoCount: 3,
    coverPhotoUrl: `http://api/api/photos/${id}/thumbnail`,
  };
}

function albums(count: number): Album[] {
  return Array.from({ length: count }, (_, i) => album(i + 1));
}

function renderSection() {
  return render(
    <MemoryRouter>
      <AlbumsSection />
    </MemoryRouter>,
  );
}

describe("AlbumsSection", () => {
  afterEach(() => {
    getAlbumsMock.mockReset();
  });

  it("shows at most 6 cards and the see-all link when there are 7", async () => {
    getAlbumsMock.mockResolvedValue(albums(7));

    renderSection();

    expect(await screen.findByRole("heading", { name: "Álbuns" })).toBeInTheDocument();
    expect(screen.getAllByRole("heading", { level: 3 })).toHaveLength(6);
    expect(screen.queryByText("Shoot 7")).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Ver todos os álbuns" })).toHaveAttribute("href", "/albums");
  });

  it("hides the see-all link with 6 or fewer", async () => {
    getAlbumsMock.mockResolvedValue(albums(6));

    renderSection();

    expect(await screen.findAllByRole("heading", { level: 3 })).toHaveLength(6);
    expect(screen.queryByRole("link", { name: "Ver todos os álbuns" })).not.toBeInTheDocument();
  });

  it("renders nothing when the API fails", async () => {
    getAlbumsMock.mockRejectedValue(new Error("offline"));

    const { container } = renderSection();

    await waitFor(() => expect(getAlbumsMock).toHaveBeenCalled());
    await Promise.resolve();
    expect(container).toBeEmptyDOMElement();
  });

  it("renders nothing when there are no albums", async () => {
    getAlbumsMock.mockResolvedValue([]);

    const { container } = renderSection();

    await waitFor(() => expect(getAlbumsMock).toHaveBeenCalled());
    await Promise.resolve();
    expect(container).toBeEmptyDOMElement();
  });
});

describe("AlbumCard", () => {
  it("links to /albums/{id} and displays the /shoot album name", () => {
    render(
      <MemoryRouter>
        <AlbumCard album={{ ...album(12), name: "Pexels", photoCount: 1 }} />
      </MemoryRouter>,
    );

    expect(screen.getByRole("link")).toHaveAttribute("href", "/albums/12");
    expect(screen.getByRole("heading", { name: "Pexels" })).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Capa de Pexels" })).toHaveAttribute(
      "src",
      "http://api/api/photos/12/thumbnail",
    );
    expect(screen.getByText("21 de dezembro de 2026")).toBeInTheDocument();
    expect(screen.getByText("1 foto")).toBeInTheDocument();
  });
});
