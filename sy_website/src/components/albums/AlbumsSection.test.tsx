import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import type { Album } from "../../models/Album";
import AlbumCard from "./AlbumCard";
import AlbumsSection from "./AlbumsSection";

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

function renderSection(albumList: Album[] | null) {
  return render(
    <MemoryRouter>
      <AlbumsSection albums={albumList} />
    </MemoryRouter>,
  );
}

describe("AlbumsSection", () => {
  it("shows at most 6 cards and the see-all link when there are 7", () => {
    renderSection(albums(7));

    expect(screen.getByRole("heading", { name: "Álbuns" })).toBeInTheDocument();
    expect(screen.getAllByRole("heading", { level: 3 })).toHaveLength(6);
    expect(screen.queryByText("Shoot 7")).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Ver todos os álbuns" })).toHaveAttribute("href", "/albums");
  });

  it("hides the see-all link with 6 or fewer", () => {
    renderSection(albums(6));

    expect(screen.getAllByRole("heading", { level: 3 })).toHaveLength(6);
    expect(screen.queryByRole("link", { name: "Ver todos os álbuns" })).not.toBeInTheDocument();
  });

  it("renders nothing while loading or when there are no albums", () => {
    const loading = renderSection(null);
    expect(loading.container).toBeEmptyDOMElement();
    loading.unmount();

    const empty = renderSection([]);
    expect(empty.container).toBeEmptyDOMElement();
  });

  it("notifies when album metadata has settled", () => {
    const onSettled = vi.fn();
    render(
      <MemoryRouter>
        <AlbumsSection albums={[]} onSettled={onSettled} />
      </MemoryRouter>,
    );

    expect(onSettled).toHaveBeenCalledOnce();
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
