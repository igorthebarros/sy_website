import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { apiUrl } from "../config";
import { clearAlbumServiceCache, getAlbumPhotos, getAlbums } from "./AlbumService";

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
    clearAlbumServiceCache();
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
    vi.useRealTimers();
    fetchMock.mockReset();
  });

  it("apiUrl joins base and path with one slash", () => {
    expect(apiUrl("/api/albums")).toBe("http://localhost:5033/api/albums");
    expect(apiUrl("api/albums")).toBe("http://localhost:5033/api/albums");
  });

  it("getAlbums requests /api/albums and prefixes cover urls", async () => {
    fetchMock.mockResolvedValue(
      jsonResponse([
        { id: 12, name: "Pexels", createdAt: "2026-12-21T14:00:00Z", photoCount: 3, coverPhotoUrl: "/api/photos/5/content" },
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
        coverPhotoUrl: "http://localhost:5033/api/photos/5/content",
      },
    ]);
  });

  it("getAlbums throws on 500", async () => {
    fetchMock.mockResolvedValue(jsonResponse({ title: "boom" }, 500));

    await expect(getAlbums()).rejects.toThrow();
  });

  it("deduplicates concurrent album requests and caches successful results for 30 seconds", async () => {
    let resolveFetch: (response: Response) => void = () => {};
    fetchMock.mockReturnValue(new Promise<Response>((resolve) => (resolveFetch = resolve)));

    const firstRequest = getAlbums();
    const concurrentRequest = getAlbums();
    expect(fetchMock).toHaveBeenCalledTimes(1);

    resolveFetch(jsonResponse([
      { id: 12, name: "Pexels", createdAt: "2026-12-21T14:00:00Z", photoCount: 3, coverPhotoUrl: "/api/photos/5/content" },
    ]));
    const albums = await firstRequest;
    await expect(concurrentRequest).resolves.toEqual(albums);
    await expect(getAlbums()).resolves.toEqual(albums);
    expect(fetchMock).toHaveBeenCalledTimes(1);

    vi.useFakeTimers();
    vi.advanceTimersByTime(30_001);
    fetchMock.mockResolvedValueOnce(jsonResponse([]));
    await expect(getAlbums()).resolves.toEqual([]);
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("does not cache 429 responses", async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse({ title: "too many requests" }, 429))
      .mockResolvedValueOnce(jsonResponse([]));

    await expect(getAlbums()).rejects.toThrow("(429)");
    await expect(getAlbums()).resolves.toEqual([]);
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("getAlbumPhotos returns null on 404", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }));

    await expect(getAlbumPhotos(99)).resolves.toBeNull();
    expect(fetchMock).toHaveBeenCalledWith("http://localhost:5033/api/albums/99/photos");
  });

  it("caches album photo lists per album and does not cache 404", async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse([
        {
          id: 5,
          url: "/api/photos/5/content",
          thumbnailUrl: "/api/photos/5/thumbnail",
          width: 2048,
          height: 1365,
          uploadedAt: "2026-12-21T14:00:00Z",
        },
      ]))
      .mockResolvedValueOnce(new Response(null, { status: 404 }));
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 404 }));

    const first = await getAlbumPhotos(12);
    await expect(getAlbumPhotos(12)).resolves.toEqual(first);
    await expect(getAlbumPhotos(99)).resolves.toBeNull();
    await expect(getAlbumPhotos(99)).resolves.toBeNull();

    expect(fetchMock).toHaveBeenCalledTimes(3);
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
