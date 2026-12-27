import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { apiUrl } from "../config";
import { getAlbumPhotos, getAlbums } from "./AlbumService";

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("AlbumService", () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.stubEnv("VITE_API_URL", "http://localhost:5033/");
    vi.stubGlobal("fetch", fetchMock);
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
    fetchMock.mockReset();
  });

  it("apiUrl joins base and path with one slash", () => {
    expect(apiUrl("/api/albums")).toBe("http://localhost:5033/api/albums");
    expect(apiUrl("api/albums")).toBe("http://localhost:5033/api/albums");
  });

  it("getAlbums requests /api/albums and prefixes cover urls", async () => {
    fetchMock.mockResolvedValue(
      jsonResponse([
        { id: 12, name: "Pexels", createdAt: "2026-12-21T14:00:00Z", photoCount: 3, coverPhotoUrl: "/api/photos/5/thumbnail" },
      ]),
    );

    const albums = await getAlbums();

    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5033/api/albums");
    expect(albums).toEqual([
      {
        id: 12,
        name: "Pexels",
        createdAt: "2026-12-21T14:00:00Z",
        photoCount: 3,
        coverPhotoUrl: "http://localhost:5033/api/photos/5/thumbnail",
      },
    ]);
  });

  it("getAlbums throws on 500", async () => {
    fetchMock.mockResolvedValue(jsonResponse({ title: "boom" }, 500));

    await expect(getAlbums()).rejects.toThrow();
  });

  it("getAlbumPhotos returns null on 404", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }));

    await expect(getAlbumPhotos(99)).resolves.toBeNull();
    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5033/api/albums/99/photos");
  });

  it("getAlbumPhotos prefixes url and thumbnailUrl", async () => {
    fetchMock.mockResolvedValue(
      jsonResponse([
        {
          id: 5,
          url: "/api/photos/5/content",
          thumbnailUrl: "/api/photos/5/thumbnail",
          width: 2048,
          height: 1365,
          uploadedAt: "2026-12-21T14:00:00Z",
        },
      ]),
    );

    const photos = await getAlbumPhotos(12);

    expect(photos).toEqual([
      {
        id: 5,
        url: "http://localhost:5033/api/photos/5/content",
        thumbnailUrl: "http://localhost:5033/api/photos/5/thumbnail",
        width: 2048,
        height: 1365,
        uploadedAt: "2026-12-21T14:00:00Z",
      },
    ]);
  });
});
