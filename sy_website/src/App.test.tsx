import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import App from "./App";
import { getAlbums } from "./services/AlbumService";
import { getInstagramPosts } from "./services/InstagramService";

vi.mock("./services/AlbumService", () => ({
  getAlbums: vi.fn(),
  getAlbumPhotos: vi.fn(),
}));

vi.mock("./services/InstagramService", () => ({
  getInstagramPosts: vi.fn(),
}));

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

describe("App", () => {
  beforeEach(() => {
    vi.mocked(getAlbums).mockResolvedValue([]);
    vi.mocked(getInstagramPosts).mockResolvedValue([]);
    vi.mocked(Element.prototype.scrollIntoView).mockClear();
  });

  it("redirects unknown routes to home", async () => {
    renderAt("/does-not-exist");

    expect(await screen.findByRole("heading", { name: "Syella Pinheiro" })).toBeInTheDocument();
  });

  it("Navbar has no Projetos link and links Álbuns to /albums", async () => {
    renderAt("/");

    const nav = await screen.findByRole("navigation");
    expect(screen.queryByRole("link", { name: "Projetos" })).not.toBeInTheDocument();
    expect(nav.querySelector('a[href="/albums"]')).toHaveTextContent("Álbuns");
    expect(nav.querySelector('a[href="/#about"]')).toHaveTextContent("Sobre");
    expect(nav.querySelector('a[href="/#contact"]')).toHaveTextContent("Contato");
  });

  it("footer is the contact anchor target", async () => {
    const { container } = renderAt("/");

    await screen.findByRole("heading", { name: "Syella Pinheiro" });
    expect(container.querySelector("footer#contact")).not.toBeNull();
  });

  it("HomePage scrolls to the hash target", async () => {
    renderAt("/#about");

    await waitFor(() => expect(Element.prototype.scrollIntoView).toHaveBeenCalled());
    const target = vi.mocked(Element.prototype.scrollIntoView).mock.contexts[0] as Element;
    expect(target.id).toBe("about");
  });
});
