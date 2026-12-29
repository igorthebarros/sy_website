import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import App from "./App";
import type { Album } from "./models/Album";
import { getAlbumPhotos, getAlbums } from "./services/AlbumService";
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
    vi.mocked(getInstagramPosts).mockClear();
    vi.mocked(Element.prototype.scrollIntoView).mockClear();
    vi.mocked(window.scrollTo).mockClear();
  });

  function scrolledIds(): string[] {
    return vi.mocked(Element.prototype.scrollIntoView).mock.contexts.map((el) => (el as Element).id);
  }

  function navLink(name: string): HTMLElement {
    const nav = screen.getByRole("navigation");
    return [...nav.querySelectorAll("a")].find((a) => a.textContent === name) as HTMLElement;
  }

  it("redirects unknown routes to home", async () => {
    renderAt("/does-not-exist");

    expect(await screen.findByRole("heading", { name: "O agora, para sempre." })).toBeInTheDocument();
  });

  it("Navbar has no Projetos link and links Álbuns to /albums", async () => {
    renderAt("/");

    const nav = await screen.findByRole("navigation");
    expect(screen.queryByRole("link", { name: "Projetos" })).not.toBeInTheDocument();
    expect(nav.querySelector('a[href="/albums"]')).toHaveTextContent("Álbuns");
    expect(nav.querySelector('a[href="/#about"]')).toHaveTextContent("Sobre");
    expect(nav.querySelector('a[href="/#contact"]')).toHaveTextContent("Contato");
  });

  it("puts Sobre after Álbuns and omits the Instagram gallery", async () => {
    vi.mocked(getAlbums).mockResolvedValue([
      {
        id: 2,
        name: "Pexels",
        createdAt: "2026-12-21T14:00:00Z",
        photoCount: 1,
        coverPhotoUrl: "http://x/1",
      },
    ]);
    const { container } = renderAt("/");

    const albumsHeading = await screen.findByRole("heading", { name: "Pexels" });
    const aboutSection = container.querySelector("#about");
    const albumsSection = container.querySelector("#albums");
    expect(aboutSection).not.toBeNull();
    expect(albumsSection).not.toBeNull();

    expect(
      albumsSection!.compareDocumentPosition(aboutSection!) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
    expect(screen.getByRole("img", { name: "Mulher relaxando em poltrona durante ensaio fotográfico" })).toBeInTheDocument();
    expect(albumsHeading).toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Últimos trabalhos" })).not.toBeInTheDocument();
    expect(getInstagramPosts).not.toHaveBeenCalled();
  });

  it("footer is the contact anchor target", async () => {
    const { container } = renderAt("/");

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    expect(container.querySelector("footer#contact")).not.toBeNull();
  });

  it("shows the landing page photo when there are no public albums", async () => {
    renderAt("/");

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    expect(screen.getByRole("img", { name: "Mulher relaxando em poltrona durante ensaio fotográfico" })).toBeInTheDocument();
    expect(document.querySelector("#albums")).not.toBeInTheDocument();
  });

  it("HomePage loads at the top instead of scrolling to an initial hash", async () => {
    renderAt("/#about");

    await waitFor(() => expect(window.scrollTo).toHaveBeenCalledWith(0, 0));
    expect(window.location.hash).toBe("");
  });
  it("scrolls to the top when navigating to another page", async () => {
    renderAt("/");
    await screen.findByRole("heading", { name: "O agora, para sempre." });
    vi.mocked(window.scrollTo).mockClear();

    fireEvent.click(navLink("Álbuns"));

    await screen.findByRole("heading", { level: 1, name: "Álbuns" });
    expect(window.scrollTo).toHaveBeenCalledWith(0, 0);
  });

  it("scrolls again when the same section link is clicked twice", async () => {
    renderAt("/");
    await screen.findByRole("heading", { name: "O agora, para sempre." });
    fireEvent.click(navLink("Contato"));
    await waitFor(() => expect(scrolledIds()).toContain("contact"));
    const before = scrolledIds().filter((id) => id === "contact").length;

    fireEvent.click(navLink("Contato"));
    await waitFor(() =>
      expect(scrolledIds().filter((id) => id === "contact").length).toBeGreaterThan(before),
    );
  });

  it("re-scrolls to About after the albums section appears", async () => {
    vi.mocked(getAlbumPhotos).mockResolvedValue([]);
    let resolveAlbums: (albums: Album[]) => void = () => {};
    vi.mocked(getAlbums).mockReturnValue(new Promise((resolve) => (resolveAlbums = resolve)));
    renderAt("/albums/1");
    await screen.findByRole("heading", { name: "Álbum 1" });

    fireEvent.click(navLink("Sobre"));
    await waitFor(() => expect(scrolledIds()).toContain("about"));
    const before = scrolledIds().length;

    await act(async () => {
      resolveAlbums([{ id: 1, name: "test-album", createdAt: "2026-12-21T14:00:00Z", photoCount: 2, coverPhotoUrl: "http://x/1" }]);
    });

    expect(await screen.findByRole("heading", { name: "Álbuns" })).toBeInTheDocument();
    await waitFor(() => expect(scrolledIds().length).toBeGreaterThan(before));
    expect(scrolledIds().at(-1)).toBe("about");
  });
  it("footer contact icons have accessible names", async () => {
    renderAt("/");

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    const footer = document.querySelector("footer#contact") as HTMLElement;
    const names = [...footer.querySelectorAll("a")].map((a) => a.getAttribute("aria-label"));
    expect(names).toEqual(["Instagram", "WhatsApp", "E-mail"]);
  });

  it("the brand link goes back to the top even from /#about", async () => {
    renderAt("/#about");
    await waitFor(() => expect(window.scrollTo).toHaveBeenCalledWith(0, 0));
    vi.mocked(window.scrollTo).mockClear();

    fireEvent.click(navLink("Syella Pinheiro"));

    await waitFor(() => expect(window.scrollTo).toHaveBeenCalledWith(0, 0));
  });
});
