import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, useNavigate } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { trackWhatsAppClick } from "./analytics/ga4";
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

vi.mock("./analytics/ga4", () => ({
  isGa4Configured: false,
  retryAnalyticsTag: vi.fn(),
  setAnalyticsConsent: vi.fn(),
  trackPageView: vi.fn(),
  trackWhatsAppClick: vi.fn(),
}));

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

function NavigateBackButton() {
  const navigate = useNavigate();
  return <button onClick={() => navigate(-1)}>Back</button>;
}

describe("App", () => {
  beforeEach(() => {
    vi.mocked(getAlbums).mockResolvedValue([]);
    vi.mocked(getAlbumPhotos).mockResolvedValue([]);
    vi.mocked(getInstagramPosts).mockResolvedValue([]);
    vi.mocked(getInstagramPosts).mockClear();
    vi.mocked(trackWhatsAppClick).mockClear();
    window.localStorage.clear();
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

  it("serves the privacy policy when analytics is not configured", async () => {
    renderAt("/privacy");

    expect(await screen.findByRole("heading", { name: "Política de privacidade e cookies" })).toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent("Rascunho em revisão");
    expect(screen.getByRole("link", { name: "Política de privacidade e cookies" })).toHaveAttribute(
      "href",
      "/privacy",
    );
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

  it("does not restore a section scroll target on initial page load", async () => {
    let resolveAlbums: (albums: Album[]) => void = () => {};
    vi.mocked(getAlbums).mockReturnValue(new Promise((resolve) => (resolveAlbums = resolve)));

    render(
      <MemoryRouter initialEntries={[{ pathname: "/", state: { scrollTarget: "about" } }]}>
        <App />
      </MemoryRouter>,
    );

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    expect(scrolledIds()).toEqual([]);

    await act(async () => {
      resolveAlbums([]);
    });
    expect(scrolledIds()).toEqual([]);
  });

  it("restores a section target when navigating back within the app", async () => {
    render(
      <MemoryRouter
        initialEntries={[
          { pathname: "/", state: { scrollTarget: "about" } },
          "/albums/1",
        ]}
        initialIndex={1}
      >
        <NavigateBackButton />
        <App />
      </MemoryRouter>,
    );

    await screen.findByRole("heading", { name: "Álbum 1" });
    fireEvent.click(screen.getByRole("button", { name: "Back" }));

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    await waitFor(() => expect(scrolledIds()).toContain("about"));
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
    const names = [...footer.querySelectorAll(".footer-icons a")].map((a) => a.getAttribute("aria-label"));
    expect(names).toEqual(["Instagram", "WhatsApp", "E-mail"]);
  });

  it("tracks WhatsApp CTA clicks by placement", async () => {
    renderAt("/");

    await screen.findByRole("heading", { name: "O agora, para sempre." });
    fireEvent.click(screen.getByRole("link", { name: "Vamos conversar" }));
    fireEvent.click(screen.getByRole("link", { name: "WhatsApp" }));

    expect(trackWhatsAppClick).toHaveBeenNthCalledWith(1, "hero", "women_family");
    expect(trackWhatsAppClick).toHaveBeenNthCalledWith(2, "footer");
  });

  it("tracks the WhatsApp CTA on an album page", async () => {
    renderAt("/albums/1");

    fireEvent.click(await screen.findByRole("link", { name: /Gostou deste trabalho/ }));

    expect(trackWhatsAppClick).toHaveBeenCalledOnce();
    expect(trackWhatsAppClick).toHaveBeenCalledWith("album");
  });

  it("the brand link goes back to the top even from /#about", async () => {
    renderAt("/#about");
    await waitFor(() => expect(window.scrollTo).toHaveBeenCalledWith(0, 0));
    vi.mocked(window.scrollTo).mockClear();

    fireEvent.click(navLink("Syella Pinheiro"));

    await waitFor(() => expect(window.scrollTo).toHaveBeenCalledWith(0, 0));
  });
});
