# Wave 4 — Optimized Photos + Albums on the Website Implementation Plan

> **Archive status:** Wave 4 is implemented on `main`. This is the original execution plan; unchecked task boxes are historical tracking, not current work items. The implementation uses SkiaSharp (not ImageSharp), and the current home order is Hero → Albums → About, differing from the former design decision to place About first. See [the testing checklist](../../../markdowns/testing-checklist.md) for current verification.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Serve processed photo variants (display + thumbnail, metadata stripped, originals discarded) and show albums on the home page, plus an all-albums page and album pages with zoom and a WhatsApp call to action. The original design requested About before Albums; the current implementation order is Hero → Albums → About.

**Architecture:**
- **Backend:** an `IPhotoProcessor` in Infrastructure (SkiaSharp 3.119.4) turns downloaded bytes into display and thumbnail JPEGs. `TelegramService` stores both and never the original. The public API adds a thumbnail endpoint and new DTO fields.
- **Frontend:** `react-router-dom` routes (`/`, `/albums`, `/albums/:id`), an `AlbumService` over the Wave 3 API, and album components that reuse `react-photo-view` for zoom.

**Tech Stack:**
- Backend: .NET 10, EF Core 10.0.16 + SQLite, SkiaSharp 3.119.4, xUnit.
- Frontend: React 19, Vite 7, TypeScript 5.9, react-router-dom 7, react-photo-view, Vitest 4 + React Testing Library + jsdom.

**Spec:** `docs/superpowers/specs/2026-12-21-wave-4-albums-design.md`. Content questions are tracked in `markdowns/open-questions-photographer.md`.

## Global Constraints

**Backend**
- Photo processing uses `SkiaSharp` **3.119.4**. The ImageSharp-specific steps below describe the rejected initial approach and are not implementation instructions.
- Display: longest side ≤ **2048** px, JPEG quality **85**.
- Thumbnail: longest side ≤ **600** px, JPEG quality **80**.
- Never upscale, apply `AutoOrient`, flatten transparency onto **white**.
- Reject input over **100,000,000** pixels.
- Remove the **EXIF, IPTC and XMP** profiles. **Keep the ICC** profile.
- Storage keys: display `{album}/{guid:N}.jpg`, thumbnail `{album}/{guid:N}_thumb.jpg`. The original bytes are never written.
- Telegram bot download limit: **20 MB** (`20 * 1024 * 1024` bytes). The reply for a document over the limit is exactly `⚠️ File too large for the bot (max 20 MB). Please export a smaller version.`
- The Wave 3 guarantees still hold:
  - the `/shoot` name is the public album title and appears in text, `alt` and page titles; storage keys remain private and URLs stay ID-based;
  - `default` and empty albums are hidden;
  - duplicates are detected per album;
  - Telegram failures reply instead of returning 500.
- Build and test with `--no-restore` after `dotnet restore sy_api/sy_api.slnx --source https://api.nuget.org/v3/index.json`.

**Frontend**
- The UI text is **Portuguese**. These strings are exact:
  - `Álbuns`, `Ver todos os álbuns`, the public `/shoot` name, `{n} fotos` / `1 foto`
  - `Carregando fotos…`, `Álbum não encontrado`, `Não foi possível carregar o álbum agora.`, `Novos álbuns em breve.`
  - `← Voltar aos álbuns`, `Gostou deste trabalho? Fale comigo no WhatsApp`
- Dates use pt-BR long format in the **`America/Sao_Paulo`** time zone (e.g. `21 de dezembro de 2026`).
- WhatsApp: `https://wa.me/5541988258888`. This is the footer's number (open question O1).
- The API base is `VITE_API_URL` with trailing slashes removed. API URLs are relative and get prefixed.
- `document.title` on an album page uses its public `/shoot` name followed by `— Syella Pinheiro`.
- Content placeholders are marked `TODO(content)` and listed in `markdowns/open-questions-photographer.md`. Every new one is added there.
- Commits are authored by the repo-local identity (personal account) and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **A wide panorama** (8000×1000) keeps its aspect ratio: display 2048×256, thumbnail 600×75. Test in Task 1.
2. **An album opened at 23:30 São Paulo time**, which is `02:30Z` the next day, shows the local date (`21 de dezembro de 2026`), not the next day. Test in Task 5.
3. **`/albums/abc`**, a non-numeric id from a typed or broken link, shows "Álbum não encontrado" without calling the API. Test in Task 6.
4. **`VITE_API_URL` with a trailing slash**, or the API unreachable:
   - no double slash in request URLs (test in Task 4);
   - the home still renders, with the Albums section hidden (test in Task 5).
5. **Navbar "Sobre" clicked on an album page** goes to the home and scrolls to the About section. Test in Task 6.

---

### Task 1: Photo processor (display + thumbnail)

**Files:**
- Modify: `sy_api/Infrastructure/Infrastructure.csproj` (add `SixLabors.ImageSharp` 3.1.12)
- Create: `sy_api/Infrastructure/Imaging/IPhotoProcessor.cs`, `sy_api/Infrastructure/Imaging/ImageSharpPhotoProcessor.cs`
- Test: `sy_api/Tests/ImageSharpPhotoProcessorTests.cs`

**Interfaces:**
- Produces (namespace `Infrastructure.Imaging`):
  - `public sealed record ProcessedPhoto(byte[] Display, byte[] Thumbnail, int Width, int Height)`. `Width` and `Height` are the display dimensions.
  - `public interface IPhotoProcessor { ProcessedPhoto Process(byte[] input); }`
  - `public sealed class PhotoProcessingException : Exception`, thrown for undecodable input or input over 100 MP.
  - `public sealed class ImageSharpPhotoProcessor : IPhotoProcessor`, with the constructor `ImageSharpPhotoProcessor(long maxPixels = MaxPixels)` and public constants `DisplayMaxSize = 2048`, `ThumbnailMaxSize = 600`, `DisplayQuality = 85`, `ThumbnailQuality = 80`, `MaxPixels = 100_000_000L`.

- [ ] **Step 1: Add the package** with `dotnet add sy_api/Infrastructure/Infrastructure.csproj package SixLabors.ImageSharp --version 3.1.12 --no-restore`, then restore from nuget.org only. Expected: restore succeeds.
- [ ] **Step 2: Write the failing tests.** Generate inputs in the test with ImageSharp: `new Image<Rgba32>(w, h)` encoded to JPEG or PNG. Decode outputs with `Image.Identify` / `Image.Load`.
  - `LargeImage_IsReducedToMaxSizes`: 4000×3000 → display 2048×1536, thumbnail 600×450, `Width == 2048`, `Height == 1536`.
  - `Panorama_KeepsAspectRatio`: 8000×1000 → display 2048×256, thumbnail 600×75.
  - `SmallImage_IsNotUpscaled`: 300×200 → display 300×200, thumbnail 300×200.
  - `ExifOrientation_IsApplied`: a 400×200 JPEG with EXIF `Orientation = 6` → display is 200×400 and has no EXIF orientation value.
  - `PersonalMetadata_IsRemoved_IccIsKept`: an input with an EXIF `GPSLatitude` value, an XMP profile and an ICC profile → output `Metadata.ExifProfile` is null or has no GPS values, `XmpProfile` is null, and `IccProfile` is not null.
  - `TransparentPng_BecomesWhiteJpeg`: a fully transparent 10×10 PNG → output decodes as JPEG, and pixel (5,5) has R, G and B all ≥ 250.
  - `GarbageBytes_Throw`: `new byte[] {1,2,3}` → `PhotoProcessingException`.
  - `TooManyPixels_Throws`: `new ImageSharpPhotoProcessor(maxPixels: 10_000)` given a 200×200 image (40,000 pixels) → `PhotoProcessingException`. Use the constructor instead of a real 100 MP image, which would allocate about 400 MB in the test.
- [ ] **Step 3: Run and see them fail** with `dotnet test sy_api/Tests/Tests.csproj --no-restore --filter FullyQualifiedName~ImageSharpPhotoProcessorTests`. Expected: compile error, the types are missing.
- [ ] **Step 4: Implement** `ImageSharpPhotoProcessor.Process`:
  1. `Image.Identify` → reject if width × height > `MaxPixels`.
  2. `Image.Load<Rgb24>`: decoding to RGB with a white background matrix, or `BackgroundColor(Color.White)`, flattens transparency.
  3. `AutoOrient`.
  4. Set `Metadata.ExifProfile`, `IptcProfile` and `XmpProfile` to null.
  5. Clone-resize with `ResizeMode.Max` for each variant, skipping the resize when the image is already within the limit.
  6. Save with `JpegEncoder { Quality = … }`.

  Wrap `UnknownImageFormatException` and `InvalidImageContentException` in `PhotoProcessingException`.
- [ ] **Step 5: Run** the same filter. Expected: all pass.
- [ ] **Step 6: Commit** — `feat(imaging): add display/thumbnail photo processor`

### Task 2: Telegram stores processed variants only

**Files:**
- Modify: `sy_api/Infrastructure/Persistence/Photo.cs` (add `string? ThumbnailKey`, `int? Width`, `int? Height`), `SyDbContext.cs` (`ThumbnailKey` max length 400)
- Create: migration `AddPhotoVariants` (generated)
- Modify: `sy_api/Service/Domain/Entities/TelegramRequest.cs` (`TelegramDocument` gains `[JsonPropertyName("file_size")] long? FileSize`)
- Modify: `sy_api/Service/Services/TelegramService.cs`, `sy_api/API/Program.cs` (`AddSingleton<IPhotoProcessor, ImageSharpPhotoProcessor>()`)
- Test: `sy_api/Tests/TelegramServiceTests.cs`, `sy_api/Tests/TelegramRequestTests.cs`

**Interfaces:**
- Consumes: `IPhotoProcessor`, `ProcessedPhoto`, `PhotoProcessingException` (Task 1).
- Produces:
  - The constructor `TelegramService(ILogger<TelegramService>, ITelegramClient, IAlbumStore, SyDbContext, IPhotoStorage, IPhotoProcessor, IConfiguration)`.
  - `Photo` rows with `StorageKey` = display key, `ThumbnailKey`, `Width`, `Height`, `ContentType = "image/jpeg"`, `SizeBytes` = display length.

- [ ] **Step 1: Update the test harness.** `FakeTelegramClient.GetByteArrayAsync` returns a real 50×40 JPEG, generated once with ImageSharp. `CreateService` passes `new ImageSharpPhotoProcessor()` by default and accepts an optional `IPhotoProcessor`. The two assertions that read file text (`"bytes:photos/photo-a.jpg"`) change to "decodes as a 50×40 JPEG".
- [ ] **Step 2: Write the failing tests**
  - `Webhook_PhotoStoresDisplayAndThumbnailOnly`: `/shoot a` + photo → exactly 2 files under `a/`, named `^[0-9a-f]{32}\.jpg$` and `^[0-9a-f]{32}_thumb\.jpg$`. The row has `ThumbnailKey` ending `_thumb.jpg`, `Width == 50`, `Height == 40`.
  - `Webhook_PngDocumentIsStoredAsJpeg`: `image/png` document (fake returns a PNG for it) → row `ContentType == "image/jpeg"`, and the key ends `.jpg`.
  - `Webhook_ProcessingFailureRepliesFailureAndStoresNothing`: the processor throws `PhotoProcessingException` → no files, no rows, reply contains `Failed to save the photo.`
  - `Webhook_DatabaseFailureRemovesBothFiles`: the existing DB-failure test also asserts that no `_thumb.jpg` remains.
  - `[Theory] Webhook_DocumentOverTelegramLimitIsRejected(long size)`, with `20 * 1024 * 1024 + 1` → reply equals the exact too-large text, no `getFile` call, no rows.
  - `TelegramRequest_DeserializesDocumentFileSize`: `"file_size": 123` → `FileSize == 123`.
- [ ] **Step 3: Run and see them fail** with the filter `TelegramServiceTests|TelegramRequestTests`.
- [ ] **Step 4: Implement.**
  - Entity fields, then the migration: `dotnet ef migrations add AddPhotoVariants --project sy_api/Infrastructure --startup-project sy_api/API --output-dir Persistence/Migrations --no-build`, run after a `--no-restore` build.
  - In `SaveUploadAsync`, after the download: call `Process` inside the existing download try, so a processing error takes the same failure path. Then save the display file, then the thumbnail. If saving the thumbnail fails, delete the display file. Insert the row. On insert failure, delete both files inside the existing guarded cleanup.
  - Check the document size before `getFile`.
  - Register the processor in DI.
- [ ] **Step 5: Run the full suite.** Expected: all pass.
- [ ] **Step 6: Commit** — `feat(telegram): store display and thumbnail variants instead of originals`

### Task 3: Public API — thumbnails and dimensions

**Files:**
- Modify: `sy_api/Service/Services/AlbumQueryService.cs`, `sy_api/API/DTOs/AlbumDTO.cs`, `sy_api/API/Controllers/AlbumsController.cs`, `sy_api/API/Controllers/PhotosController.cs`
- Test: `sy_api/Tests/AlbumQueryServiceTests.cs`, `sy_api/Tests/AlbumApiControllerTests.cs`

**Interfaces:**
- Consumes: `Photo.ThumbnailKey`, `Width`, `Height` (Task 2).
- Produces:
  - `record PhotoSummary(int Id, DateTime UploadedAt, int? Width, int? Height)`.
  - `IAlbumQueryService.GetPublicPhotoThumbnailFileAsync(int photoId, CancellationToken ct = default) → Task<PhotoFile?>`. It returns `ThumbnailKey ?? StorageKey`, with the same visibility rules as `GetPublicPhotoFileAsync`.
  - DTOs: `PhotoDto(int Id, string Url, string ThumbnailUrl, int? Width, int? Height, DateTime UploadedAt)` and `PhotoUrls.Thumbnail(int id) => "/api/photos/{id}/thumbnail"`.
  - `AlbumDto.CoverPhotoUrl` = `PhotoUrls.Thumbnail(coverId)`.
  - Route `GET /api/photos/{id:int}/thumbnail`, with the same 404 rules and `Cache-Control: public, max-age=31536000, immutable` as `/content`.

- [ ] **Step 1: Write the failing tests.** Extend `SeededAlbums`: `OlderFirst` gets `ThumbnailKey = "older/1_thumb.jpg"`, `Width = 2048`, `Height = 1365`. The other photos keep null as legacy rows.
  - `GetPublicPhotoThumbnailFile_UsesThumbnailKey` → `"older/1_thumb.jpg"`.
  - `GetPublicPhotoThumbnailFile_FallsBackToDisplayForLegacyRows`: `OlderSecond` → `"older/2.png"`.
  - `GetPublicPhotoThumbnailFile_ReturnsNullForDefaultAlbum`.
  - `GetAlbums_CoverUrlPointsToThumbnail`: JSON contains `"coverPhotoUrl":"/api/photos/{OlderFirst.Id}/thumbnail"`.
  - `GetAlbumPhotos_IncludesThumbnailUrlAndDimensions`: JSON contains `"thumbnailUrl":"/api/photos/{id}/thumbnail"`, `"width":2048`, `"height":1365`, and `"width":null` for the legacy row.
  - `GetPhotoThumbnail_StreamsThumbnailWithCacheHeader` and `GetPhotoThumbnail_Returns404WhenFileMissing`.
- [ ] **Step 2: Run and see them fail** with the filter `AlbumQueryServiceTests|AlbumApiControllerTests`.
- [ ] **Step 3: Implement** the service method, the projections, the DTOs and the controller action. Share the streaming code between `content` and `thumbnail` through a private helper.
- [ ] **Step 4: Run the full suite.** Expected: all pass.
- [ ] **Step 5: Commit** — `feat(api): add photo thumbnails and dimensions to the public API`

### Task 4: Frontend test setup, config and AlbumService

**Files:**
- Modify: `sy_website/package.json`:
  - dev dependencies `vitest@^3.2.4`, `@testing-library/react@^16.3.0`, `@testing-library/dom@^10.4.0`, `@testing-library/jest-dom@^6.6.3`, `jsdom@^26.1.0`;
  - scripts `"test": "vitest run"`, `"lint": "eslint ."`.
- Modify: `sy_website/src/services/InstagramService.tsx`, `sy_website/src/components/footer/Footer.tsx`
- Modify: `sy_website/vite.config.ts` (a `test` block with `environment: "jsdom"` and `setupFiles: ["./src/test/setup.ts"]`; import `defineConfig` from `vitest/config`)
- Create: `sy_website/src/test/setup.ts`. It imports `@testing-library/jest-dom/vitest`, calls `cleanup` after each test, and stubs `Element.prototype.scrollIntoView` with `vi.fn()`.
- Create: `sy_website/src/config.ts`, `sy_website/src/models/Album.ts`, `sy_website/src/services/AlbumService.ts`
- Test: `sy_website/src/services/AlbumService.test.ts`

**Interfaces:**
- Produces:
  - `config.ts`:
    - `export function apiUrl(path: string): string`. It reads `import.meta.env.VITE_API_URL` **at call time** (so tests can use `vi.stubEnv`), removes its trailing slashes, and joins with exactly one `/`. A missing base gives a relative path;
    - `export const WHATSAPP_URL = "https://wa.me/5541988258888"`, `INSTAGRAM_URL = "https://instagram.com/syellapinheiro.co"`, `CONTACT_EMAIL = "syellapinheiro@gmail.com"`. These move out of `Footer.tsx`, and Footer imports them.
  - `models/Album.ts`:
    - `export type Album = { id: number; createdAt: string; photoCount: number; coverPhotoUrl: string }`;
    - `export type AlbumPhoto = { id: number; url: string; thumbnailUrl: string; width: number | null; height: number | null; uploadedAt: string }`.
  - `services/AlbumService.ts`:
    - `export async function getAlbums(): Promise<Album[]>`, which prefixes `coverPhotoUrl` and throws on a non-OK response;
    - `export async function getAlbumPhotos(id: number): Promise<AlbumPhoto[] | null>`, which returns `null` on 404, throws on other errors, and prefixes `url` and `thumbnailUrl`.
  - `InstagramService.tsx` switches from its own `API_BASE_URL` to `apiUrl("/instagram/posts")` and drops its `console.log`.

- [ ] **Step 1: Install** with `npm install -D vitest@^3.2.4 @testing-library/react@^16.3.0 @testing-library/dom@^10.4.0 @testing-library/jest-dom@^6.6.3 jsdom@^26.1.0` in `sy_website`, and add the scripts and the config. Expected: `npm test` runs with "No test files found".
- [ ] **Step 2: Write the failing tests** (mock `fetch` with `vi.stubGlobal`):
  - `apiUrl joins base and path with one slash`: base `http://localhost:5033/` + `/api/albums` → `http://localhost:5033/api/albums`.
  - `getAlbums requests /api/albums and prefixes cover urls`.
  - `getAlbums throws on 500`.
  - `getAlbumPhotos returns null on 404`.
  - `getAlbumPhotos prefixes url and thumbnailUrl`.
- [ ] **Step 3: Run and see them fail** with `npm test`. Expected: module not found.
- [ ] **Step 4: Implement** `config.ts`, the models and `AlbumService.ts`. Update `Footer.tsx` to use the constants and `InstagramService.tsx` to use `apiUrl`.
- [ ] **Step 5: Run** `npm test` and `npm run build`. Expected: tests pass and the build succeeds.
- [ ] **Step 6: Commit** — `feat(web): add album service, config and frontend test setup`

### Task 5: Album card and home Albums section

**Files:**
- Create: `sy_website/src/utils/format.ts`, `sy_website/src/components/albums/AlbumCard.tsx`, `AlbumGrid.tsx`, `AlbumsSection.tsx`, `Albums.css`
- Test: `sy_website/src/utils/format.test.ts`, `sy_website/src/components/albums/AlbumsSection.test.tsx`

**Interfaces:**
- Consumes: `Album`, `getAlbums` (Task 4).
- Produces:
  - `format.ts`:
    - `export function formatAlbumDate(isoUtc: string, timeZone = "America/Sao_Paulo"): string`;
    - `export function formatPhotoCount(n: number): string`, which gives `"1 foto"` or `"{n} fotos"`.
  - `AlbumCard({ album }: { album: Album })`:
    - a `Link` to `/albums/{id}` wrapping a cover `<img loading="lazy" alt="Capa de {name}">`;
    - an `<h3>{name}</h3>`, the date and the count.
  - `AlbumGrid({ albums }: { albums: Album[] })`: a responsive grid of cards. It has 3, 2 or 1 columns at more than 900 px, 600–900 px, and under 600 px.
  - `AlbumsSection()`: `<section id="albums">` with the heading `Álbuns`. It fetches once and renders the first 6. It shows the `Ver todos os álbuns` link to `/albums` only when there are more than 6. It renders **nothing** (returns `null`) while loading, on error, or when the list is empty.

- [ ] **Step 1: Write the failing tests**
  - `formatAlbumDate("2026-12-21T14:00:00Z")` → `"21 de dezembro de 2026"`.
  - `formatAlbumDate("2026-12-22T02:30:00Z")` → `"21 de dezembro de 2026"` (the Review Focus 2 case).
  - `formatPhotoCount(1)` → `"1 foto"`, `formatPhotoCount(3)` → `"3 fotos"`.
  - `AlbumsSection shows at most 6 cards and the see-all link when there are 7`.
  - `AlbumsSection hides the see-all link with 6 or fewer`.
  - `AlbumsSection renders nothing when the API fails`: `getAlbums` is mocked to reject → `container` is empty.
  - `AlbumsSection renders nothing when there are no albums`.
  - `AlbumCard links to /albums/{id} and shows the public /shoot name`.

  Render inside a `MemoryRouter`, and mock `../../services/AlbumService` with `vi.mock`.
- [ ] **Step 2: Run and see them fail** with `npm test`.
- [ ] **Step 3: Implement.** Use `Intl.DateTimeFormat("pt-BR", { day: "numeric", month: "long", year: "numeric", timeZone })`. Card styles use the current ivory, rose-sand, berry, dark-coffee and clay palette: 4:3 cover with `object-fit: cover`.
- [ ] **Step 4: Run** `npm test` and `npm run build`. Expected: pass.
- [ ] **Step 5: Commit** — `feat(web): add album cards and home albums section`

### Task 6: Routing, album pages and navigation

**Files:**
- Modify: `sy_website/src/main.tsx` (wrap in `BrowserRouter`), `sy_website/src/App.tsx` (Routes), `sy_website/src/components/navbar/Navbar.tsx`, `sy_website/src/components/footer/Footer.tsx` (`id="contact"`)
- Create: `sy_website/src/pages/HomePage.tsx`, `AlbumsPage.tsx`, `AlbumPage.tsx`, `sy_website/src/components/whatsapp/WhatsAppCta.tsx`, `Pages.css`
- Test: `sy_website/src/pages/AlbumPage.test.tsx`, `sy_website/src/pages/HomePage.test.tsx`, `sy_website/src/App.test.tsx`

**Interfaces:**
- Consumes: `getAlbums`, `getAlbumPhotos` (Task 4); `AlbumGrid`, `AlbumsSection`, `formatAlbumDate`, `formatPhotoCount` (Task 5); `WHATSAPP_URL` (Task 4).
- Produces:
  - `App()`: `<Routes>` with `/` → `HomePage`, `/albums` → `AlbumsPage`, `/albums/:id` → `AlbumPage` and `*` → `<Navigate to="/" replace />`. `Navbar` and `Footer` render on every route.
  - `HomePage()`:
    - renders Hero, AlbumsSection, then About; the Instagram `Gallery` is not rendered on the homepage;
    - on mount, and whenever `location.hash` changes, calls `document.getElementById(hash.slice(1))?.scrollIntoView({ behavior: "smooth" })`.
  - `AlbumsPage()`: heading `Álbuns`, `AlbumGrid` with all albums, the empty state `Novos álbuns em breve.`, and loading and error states.
  - `AlbumPage()`:
    - parses `:id` with `Number`; a non-integer or ≤ 0 shows `Álbum não encontrado` **without fetching**;
    - heading with the public `/shoot` name;
    - a `PhotoProvider` grid: a thumbnail `<img>` with `alt="Foto {n} de {name}"` inside a `PhotoView src={photo.url}`. When width/height are present, they go on the `<img>` to avoid layout shift;
    - the `← Voltar aos álbuns` link to `/albums`;
    - `WhatsAppCta` at the end;
    - sets `document.title`.
  - `WhatsAppCta()`: a link to `WHATSAPP_URL` with `target="_blank" rel="noreferrer"` and the text `Gostou deste trabalho? Fale comigo no WhatsApp`.
  - Navbar links: `Álbuns` → `/albums`, `Sobre` → `/#about`, `Contato` → `/#contact`, all as router `Link`s. The old `Projetos` link is removed.

- [ ] **Step 1: Write the failing tests** (mock `AlbumService`):
  - `AlbumPage shows photos, back link and WhatsApp CTA`: the route `/albums/12` with 2 photos → 2 images with `alt` `Foto 1 do Álbum 12` and `Foto 2 do Álbum 12`, a link to `/albums`, and a link with `href="https://wa.me/5541988258888"`. `document.title === "Álbum 12 — Syella Pinheiro"`.
  - `AlbumPage shows not found when the API returns null`.
  - `AlbumPage shows not found for /albums/abc without calling the API`: `getAlbumPhotos` not called (Review Focus 3).
  - `AlbumPage shows an error message when loading fails` → `Não foi possível carregar o álbum agora.`
  - `HomePage scrolls to the hash target`: render `/#about` → `scrollIntoView` called on `#about` (Review Focus 5).
  - `App redirects unknown routes to home` and `Navbar has no Projetos link and links Álbuns to /albums`.
- [ ] **Step 2: Run and see them fail** with `npm test`.
- [ ] **Step 3: Implement** the pages, routes, navbar, footer id and CTA.
- [ ] **Step 4: Run** `npm test` and `npm run build`. Expected: pass.
- [ ] **Step 5: Commit** — `feat(web): add album pages, routing and navigation`

### Task 7: Hero, mobile, SEO, docs and end-to-end check

**Files:**
- Modify: `sy_website/src/components/hero/Hero.tsx`, `Hero.css`.
  - Scroll cue: a down-arrow link to `#albums`, labelled `aria-label="Ver álbuns"`.
  - Remove the responsive TODO by making it fully responsive.
  - Add a `TODO(content)` comment on the background image (open question C1).
- Modify: `sy_website/src/components/gallery/Gallery.tsx`, `Gallery.css`. Use the Portuguese strings from Global Constraints and remove the commented-out fetch block. Keep the layout: 1 column under 600 px.
- Modify: `sy_website/index.html`:
  - `lang="pt-BR"`;
  - `<title>Syella Pinheiro — Fotografia de Casamentos, Aniversários e Infantil</title>`;
  - `meta name="description"`, with a `TODO(content)` for the city (C2);
  - `og:title` and `og:description`;
  - **no** `og:image` (C1).
- Modify: `markdowns/open-questions-photographer.md` (add any new placeholder found), `PROJECT_DOCUMENTATION.md` (image processing, API contract, routes), `markdowns/project-review-and-action-plan.md` (Wave 4 checklist and status), `markdowns/testing-checklist.md`, `markdowns/photographer-website-conversion-research.md` (decisions taken)
- Test: `sy_website/src/components/hero/Hero.test.tsx`

- [ ] **Step 1: Write the failing test** `Hero has a scroll cue to #albums`: a link with name `Ver álbuns` and `href="#albums"`.
- [ ] **Step 2: Run and see it fail** with `npm test`.
- [ ] **Step 3: Implement** the Hero, CSS, Gallery strings and `index.html`.
- [ ] **Step 4: Full verification.** Run:
  - `dotnet build sy_api/sy_api.slnx --no-restore` (0 errors) and `dotnet test sy_api/Tests/Tests.csproj --no-restore` (all pass);
  - in `sy_website`: `npm test` (all pass), `npm run build` (succeeds) and `npm run lint` (no new errors in the files this wave touched; record pre-existing ones).
- [ ] **Step 5: Runtime smoke.**
  - Start the API, check `GET /api/albums` → 200, and stop it.
  - With `npm run dev`, open `/` in the browser pane at desktop and mobile widths:
    - the Hero shows the arrow;
    - the Albums section is hidden with an empty DB;
    - `/albums` shows `Novos álbuns em breve.`;
    - `/albums/abc` shows `Álbum não encontrado`;
    - there are no console errors.
- [ ] **Step 6: Update the four docs and the open-questions file**, with real numbers and the new placeholders.
- [ ] **Step 7: Commit** — `feat(web): hero scroll cue, mobile and SEO; docs for Wave 4`
- [ ] **Step 8 (user, optional): Real Telegram check.**
  - Send `/shoot portfolio-teste`, then a large original as a file (≤ 20 MB) and a phone portrait photo.
  - Check that the stored files are ≤ 2048 px and `_thumb` ≤ 600 px, with no GPS.
  - Check that the home shows the album and that zoom works on a phone.
