# Wave 4 — Optimized photos + albums on the website (design)

> Date: 2026-12-21 · Branch: `wave-4-albums` (from `main` after PR #11)
> Research behind the decisions: `markdowns/photographer-website-conversion-research.md`
>
> **Status note (2026-12-29):** This records design intent, not every current implementation detail. The design selected About before Albums, but the current `HomePage` renders Hero → Albums → About. The current album API includes `name`, and `coverPhotoUrl` serves the display image rather than the proposed thumbnail. The Instagram gallery is not rendered; the backend retains separate Instagram routes. The implementation uses SkiaSharp, not the initial ImageSharp proposal.

## Intent and why

The site is a **public portfolio for prospective clients**. Albums the photographer sends via Telegram (Wave 3) must now be **seen on the website**, where visitors browse and zoom. The goal is conversion: a visitor should see the work immediately and have a one-tap path to contact (WhatsApp).

The user decided that the site **must not serve original photos**: originals are always far too large. It serves **good, but reduced, quality**.

## Goals

1. **Backend, optimized photos.** Every upload produces two JPEG variants, and the original is **not stored**:
   - **display**: longest side ≤ 2048 px, quality 85. Used for zoom.
   - **thumbnail**: longest side ≤ 600 px, quality 80. Used for covers and grids.

   Both are auto-oriented (EXIF orientation applied), have **personal metadata stripped** (EXIF, including GPS, plus IPTC and XMP), **keep the ICC colour profile** (it holds no personal data, and dropping it would shift Adobe RGB/P3 colours), and are never upscaled.
2. **Backend, API.** Expose thumbnail and display URLs plus display dimensions so the site can lay out grids without layout shift.
3. **Frontend home.** The design decision dated 2026-12-27 was Hero, About, then an **Albums section** showing the **6 most recent albums**. The current implementation differs: Hero, Albums, About. The Hero gets a scroll cue.
4. **Frontend pages.** `/albums` lists all albums. `/albums/:id` shows the photo grid with zoom (`react-photo-view`) and ends with a **WhatsApp call to action**.
5. **Conversion basics.**
   - "Contato" is reachable from the navbar.
   - Mobile responsiveness for the Hero and album grid; the legacy Instagram Gallery is not rendered.
   - Basic SEO: `lang="pt-BR"`, title, meta description, `og:image`, and a per-page title on album pages.

## Non-goals

- Testimonials section. The About content and consent-based GA4 tracking were implemented after this design.
- Separate album titles or captions. The `/shoot` name is used as the public title (decision updated 2026-12-27).
- Paging, filtering, search.
- Production hosting was outside the original Wave 4 scope; Docker/Nginx hosting and SPA deep-link fallback were added later.
- Re-processing the photos stored during Wave 3 manual tests (see "Existing data").
- Integrating the legacy Instagram gallery into the album experience; its component remains unused.

## Anti-goals

- Serving an original or any file larger than the display variant.
- Leaking personal photo metadata, especially **GPS location**, camera serial or author fields, through public images.
- Exposing storage keys or client/location fields. The `/shoot` name is intentionally used for public album text, `alt` text and page titles; photo URLs remain ID-based.
- A home page that is heavy on mobile: covers and grids must load thumbnails only.
- Showing an empty "Álbuns" heading when there are no public albums yet.

## Constraints

- Backend layering stays `API → Service → Infrastructure`. Image processing lives in **Infrastructure** behind an interface, so Service and tests stay independent of the library.
- **Image library (updated during implementation): `SkiaSharp` 3.119.4, MIT license.** ImageSharp 3.1.12 had known advisories, and 3.2.x requires a Six Labors license key to build in Release. The user chose SkiaSharp, the fallback named below. Original text:
- ~~**Image library: `SixLabors.ImageSharp` pinned to 3.1.x (3.1.12).**~~
  - Its Six Labors Split License is free for organisations under US$1M annual revenue. We verified this for 3.1.x.
  - We did **not** verify the 4.x terms, so do not upgrade to 4.x without re-checking the license.
  - Fallback if the license is unacceptable: SkiaSharp (MIT).
- All Wave 3 guarantees remain:
  - `GET /api/albums` returns the `/shoot` name as the public album title;
  - the `default` and empty albums stay hidden;
  - duplicates are detected per album;
  - failures reply to Telegram instead of returning 500.
- Frontend: React 19 + Vite 7 + TypeScript strict, ivory/rose-sand/berry/dark-coffee/clay palette, Portuguese UI text. The API base comes from `VITE_API_URL`, and API URLs are relative, so the site prefixes them.
- Restore and build on this machine need `--source https://api.nuget.org/v3/index.json` and `--no-restore` (broken private NuGet feed).

## Approaches considered (reducing photo size)

| | Approach | Trade-off |
|---|---|---|
| **A** | **Process on upload in the API: generate display + thumbnail, discard the original** | Quality we control, a fast site, metadata stripped. Costs an image library and some CPU per upload (one uploader, so negligible). |
| B | Resize on request, with a cache | Any size on demand, but the first view is slow and caching adds complexity with no portfolio benefit. |
| C | Rely on Telegram's photo compression (reject documents) | No code. But Telegram compresses heavily, produces no thumbnails, and contradicts "good quality". |

**Chosen: A** (user decision). The original is not kept (my proposal, accepted): the photographer keeps her originals.

## Approaches considered (where albums appear)

| | Approach | Trade-off |
|---|---|---|
| A | Separate `/albums` page reachable from the menu | Visitors who land on the home rarely click into a page they don't know is worth it. |
| **B** | **Albums section after About on the home, plus album pages** | Matches the updated home order selected by the photographer on 2026-12-27. |

**Chosen: B** (user decision, updated 2026-12-27).

## Design

### Backend

**Image processing (Infrastructure).**
- `IPhotoProcessor` with one operation: take the downloaded bytes and return two JPEG byte arrays (display and thumbnail) plus the display width and height.
- The ImageSharp implementation must, in order:
  1. Load the image. Reject images whose decoded size exceeds 100 megapixels, to guard against decompression bombs.
  2. Apply `AutoOrient`.
  3. Remove the EXIF, IPTC and XMP profiles, and **keep the ICC profile** (my call). Without converting pixels to sRGB, which 3.1.x may not support, keeping the ICC profile is the only way Adobe RGB or Display P3 photos keep their colours in the browser. The profile is a few KB and has no personal data.
  4. Resize with `ResizeMode.Max` and no upscaling.
  5. Encode JPEG at quality 85 (display) and quality 80 (thumbnail).
- PNG and WEBP inputs become JPEG; transparent areas are flattened onto white.
- An image that cannot be decoded raises a processing error.

**Telegram upload flow (`TelegramService.SaveUploadAsync`).**
- Download, then process, then save **two** storage keys: `{album}/{guid}.jpg` and `{album}/{guid}_thumb.jpg`. Then insert the `Photo` row.
- The original bytes are never written to storage.
- A processing error is handled like a download failure: failure reply, nothing stored.
- **Telegram's 20 MB bot download limit (my call).** `getFile` cannot fetch files larger than 20 MB. `TelegramDocument` gains `file_size`. When it exceeds 20 MB, the bot replies `⚠️ File too large for the bot (max 20 MB). Please export a smaller version.` and does not call `getFile`.
- If the DB insert fails, both files are deleted, with the existing guarded cleanup and concurrent-duplicate recheck.
- `ContentType` is always `image/jpeg`. `SizeBytes` is the display size.
- Document acceptance stays JPG/PNG/WEBP by mime type.

**Schema (new migration).** `Photo` gains:
- `ThumbnailKey` (nullable string);
- `Width` and `Height` (nullable int), which are the display dimensions.

They are nullable so rows from Wave 3 manual tests stay valid.

**Public API (changed contract).**
- `GET /api/albums` → `{ id, createdAt, photoCount, coverPhotoUrl }`. `coverPhotoUrl` now points to the cover's **thumbnail**.
- `GET /api/albums/{id}/photos` → `{ id, url, thumbnailUrl, width, height, uploadedAt }`.
  - `url` is the display file and `thumbnailUrl` is the thumbnail.
  - `width` and `height` may be null for legacy rows.
- `GET /api/photos/{id}/content` serves the display file, unchanged.
- **New:** `GET /api/photos/{id}/thumbnail` serves the thumbnail. It falls back to the display file when `ThumbnailKey` is null. Same visibility rules, 404 behaviour and immutable cache header as `content`.

**Existing data.** Rows stored before this wave keep working through the fallback. Their files are originals and are not re-processed. The photographer can re-send those albums, and the DB can be reset in dev.

### Frontend

**Routing.**
- `react-router-dom` (already installed) with `BrowserRouter`.
- Routes:
  - `/` (Home: Hero, Albums section, About; Footer is outside the route content);
  - `/albums` (all albums);
  - `/albums/:id` (album page);
  - `/privacy` (privacy-policy draft, added after this design);
  - a catch-all that redirects to `/`.
- Navbar links must work from any page (my call):
  - "Álbuns" → `/albums`. This page always exists, even when the home section is hidden.
  - "Sobre" → `/#about`.
  - "Contato" → `/#contact`.
  - The old "Projetos" link (to the Instagram section) is **removed**. The Instagram gallery is not rendered; Instagram remains available through the footer icon and separate backend routes.
  - The home scrolls to the hash on load.
- The footer gets `id="contact"`, because today no element has it and the "Contato" link is dead.

**Data layer.**
- `src/models/Album.ts` and `src/services/AlbumService.ts`, with:
  - `getAlbums()`;
  - `getAlbumPhotos(id)`, which returns `null` on 404 and throws on other errors.
- Relative URLs are prefixed with `VITE_API_URL`.

**Albums section (home).**
- Shows the first 6 albums from `getAlbums()` (the API orders them newest first).
- Section heading "Álbuns".
- Cards in a grid: 3 columns on desktop, 2 on tablet, 1 on phone.
- **Hidden entirely** when the list is empty or the request fails. About and the footer remain visible.
- "Ver todos os álbuns" → `/albums`, shown only when there are more than 6 albums.

**Album card.**
- Cover: `coverPhotoUrl` thumbnail, `loading="lazy"`, fixed aspect ratio (4:3, `object-fit: cover`).
- Label with the public name supplied after `/shoot`.
- Date formatted in pt-BR (e.g. "21 de dezembro de 2026") from the UTC `createdAt`, **in the `America/Sao_Paulo` timezone** (my call: the business is in Brazil, so an album created at 22:00 local time must not show the next day). Tests pass the timezone explicitly so they give the same result on every machine.
- "{n} fotos" ("1 foto" when there is one).
- The whole card links to `/albums/{id}`.

**Album page.**
- Heading with the public `/shoot` name, date and photo count.
- Grid of thumbnails using `width`/`height` for the aspect ratio when present.
- `PhotoProvider`/`PhotoView` with `src` = display `url` for zoom.
- "← Voltar aos álbuns" link.
- At the end, a call to action: "Gostou deste trabalho? Fale comigo no WhatsApp", linking to the same `wa.me` number as the footer (moved to a shared constant).
- States:
  - loading: "Carregando fotos…";
  - 404: "Álbum não encontrado", with a link home;
  - other errors: "Não foi possível carregar o álbum agora."
- `document.title` uses the public `/shoot` name followed by "— Syella Pinheiro".

**All-albums page.**
- The same card grid with every album.
- Empty state: "Novos álbuns em breve."

**Hero.**

- A scroll cue (down arrow) linking to `#albums`, with a fallback to About when there are no albums.
- Mobile responsiveness was completed as part of the implementation.

**Instagram gallery component.** It remains in source but is not rendered on the homepage, avoiding duplication with Telegram albums.

**Historical SEO proposal (`index.html`; updated after this design).**
- `lang="pt-BR"`.
- The current title and description describe photography for women and families in Curitiba.
- `og:title` and `og:description`.
- The original `public/sponge.png` proposal was a placeholder meme. The Hero now uses `syella-landing.jpeg`; `og:image` remains omitted pending confirmation of the share image and production domain.
- `alt` texts identify the photo using its public `/shoot` album title.

### Tests

**Backend (xUnit).**
- Processor, using images generated in the test:
  - the output never exceeds 2048 and 600 px;
  - small images are not upscaled;
  - EXIF orientation is applied;
  - all metadata is removed (an EXIF GPS tag written into the input is absent from the output);
  - a PNG with transparency becomes a JPEG;
  - garbage bytes raise an error;
  - an oversized image is rejected.
- Telegram service. The fake client now returns real tiny JPEG bytes. Tests check:
  - two files per upload, with no original;
  - a processing failure gives the failure reply;
  - a DB failure deletes both files.
- API:
  - the thumbnail endpoint, including the legacy fallback;
  - new DTO fields;
  - the cover URL points to the thumbnail.

**Frontend.** Add **Vitest + React Testing Library + jsdom** (the Wave 2+ testing strategy names them). Tests:
- `AlbumService`: URL prefixing, and 404 → `null`;
- `AlbumCard`: label, pt-BR date, singular and plural photo count, link target;
- Albums section: hidden when empty or on error, at most 6 cards, "Ver todos" only when there are more than 6;
- Album page: not-found state, public `/shoot` title, WhatsApp call to action present.

**Manual.** Real Telegram upload of a large original sent as a file. Check that the display file is ≤ 2048 px with no EXIF/GPS (inspect the file), the home shows the album, and zoom works on a phone viewport.

### Docs

Update the action plan (Wave 4 checklist + status), the testing checklist, PROJECT_DOCUMENTATION (API contract changes, image processing, routes) and the research doc (decisions made).

## Pending content (from the photographer, not blocking the build)

Tracked, with status and placeholders, in `markdowns/open-questions-photographer.md`. That file is updated at every step until the testing phase.

- A real hero/share photo to replace `public/sponge.png`.
- The city or region served, for the meta description.
- (Existing) real About text and photos, and testimonials.

## Left to the builder

- Exact component and file names, and CSS details within the existing visual style.
- How the home scrolls to a hash after navigation.
- Exact ImageSharp encoder options beyond quality (e.g. progressive JPEG on or off).
- Whether the processor runs `ResizeMode.Max` once per variant or derives the thumbnail from the display image.
