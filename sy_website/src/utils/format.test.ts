import { describe, expect, it } from "vitest";
import { formatAlbumDate, formatPhotoCount } from "./format";

describe("formatAlbumDate", () => {
  it("formats a UTC timestamp as a long pt-BR date", () => {
    expect(formatAlbumDate("2026-12-21T14:00:00Z")).toBe("21 de dezembro de 2026");
  });

  it("uses São Paulo time, so 02:30Z is still the previous day", () => {
    expect(formatAlbumDate("2026-12-22T02:30:00Z")).toBe("21 de dezembro de 2026");
  });
});

describe("formatPhotoCount", () => {
  it("uses the singular for one photo", () => {
    expect(formatPhotoCount(1)).toBe("1 foto");
  });

  it("uses the plural otherwise", () => {
    expect(formatPhotoCount(3)).toBe("3 fotos");
  });
});
