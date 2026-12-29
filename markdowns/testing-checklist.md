# Testing Checklist

> Last updated: 2026-12-29
> Scope: Current project testability baseline and repeatable PR validation checklist.

## Purpose

This file is the single source of truth for testing status and routines.
Update it every time a PR is merged so the team always knows what is tested, what is partially testable, and what is still blocked.

### Current implementation status

- Waves 0–4 are implemented: Telegram uploads persist to SQLite, processed photos are served through the public album API, and the React site displays albums.
- The Instagram gallery is not rendered on the site. Instagram endpoints remain in the backend and can be tested separately when credentials are available.
- Consent-based GA4 tracking, versioned consent storage, the privacy page, and automated consent/event tests are present on `main`. Real GA4 collection still needs distinct property IDs and pre-production validation.
- The previous execution counts below are a dated baseline, not a report of tests run on 2026-12-29. Use the commands in the standard checklist to validate the current checkout.

## Historical execution baseline (2026-12-21)

### Verified by execution

- Backend build: PASS (`dotnet build sy_api/sy_api.slnx`, 0 errors).
- Backend unit tests: PASS (`dotnet test sy_api/Tests/Tests.csproj`) with **112** passed tests (98 after Wave 4 + 14 from the minor follow-ups). Release build and `dotnet publish -c Release`: PASS.
- Frontend unit tests: PASS (`npm test` in `sy_website`, Vitest) with **40** passed tests in 6 files. `npm audit`: 2 high-severity vulnerabilities reported on 2026-12-21 (`npm ci`).
- Frontend type check: PASS (`npx tsc -p tsconfig.app.json --noEmit`); lint: PASS (`npm run lint`, 0 problems).
- API runtime smoke (Development): PASS (`GET /swagger/v1/swagger.json` returned 200).
- Telegram webhook smoke: PASS (`POST /api/telegram/webhook` without the secret header, or with a wrong one, returned 401).
- Wave 3 runtime smoke (2026-12-21): PASS. On startup the API created `sy.db` and applied the `InitialAlbums` migration; `GET /api/albums` → `200 []`; `GET /api/albums/9999/photos` → `404`; `GET /api/photos/9999/content` → `404`; `GET /api/albums/abc/photos` → `404`.
- Frontend production build: PASS (`npm run build`, 2026-12-21).
- Docker images: PASS (`docker build` API and frontend, 2026-12-21).
- Docker Compose runtime: PASS (2026-12-21). API `/healthz` is healthy, `/api/albums` returns `200 []`, `/albums/abc` serves the SPA fallback, and the web site serves on port 8080.
- Project test runner: [scripts/Test-Project.ps1](../scripts/Test-Project.ps1) added and verified end-to-end on 2026-12-21. Backend 112 tests, frontend 40 tests, build/lint, Docker build, health, Albums API, SPA routes, and Telegram secret rejection pass.
- Manual integration procedure: [Manual End-to-End Testing Guide](manual-end-to-end-testing.md) for real Telegram, SQLite, image processing, restart persistence and website verification.
- Wave 6 container/CI files: API and frontend Dockerfiles, Compose, nginx SPA proxy, and three GitHub Actions workflows added (2026-12-21).
- Wave 4 runtime smoke (2026-12-21, API + `npm run dev` with `VITE_API_URL=http://localhost:5033`, browser pane, desktop and 375 px mobile): PASS.
  - The API applied `AddPhotoVariants` on startup.
  - `/` shows the Hero with its scroll cue; the Albums section is hidden with an empty DB.
  - `/albums` shows "Novos álbuns em breve."; `/albums/abc` shows "Álbum não encontrado".
  - With a temporary seeded album, the home section, card (date in pt-BR, "3 fotos"), album page grid, zoom (loads `/content`) and WhatsApp call to action all worked on desktop and mobile. The seed was removed afterwards.
  - Historical observation from that smoke only: the local API returned 500 for `/instagram/posts` without Instagram configuration. The `Gallery` component is not rendered by the current home page; this is not a current site-console finding.
  - Note: the local `sy_website/.env` points `VITE_API_URL` to `https://localhost:32769` (Docker). Run the dev server with `VITE_API_URL=http://localhost:5033` when the API runs with `dotnet run`.

> **Restore note:** if `dotnet build` fails with `NU1301` against a private feed configured globally on the machine, restore from nuget.org only: `dotnet restore sy_api/sy_api.slnx --source https://api.nuget.org/v3/index.json`, then build with `--no-restore`.

### Automated Telegram coverage (added 2026-12-21)

These are unit tests with a fake Telegram client and a temporary storage folder. They do **not** replace the manual real-Telegram checks below; they cover the behavior that the 2026-10-08 manual session left unverified.

| Scenario | Test |
|---|---|
| Unauthorized `from.id` is ignored (no API calls, no files) | `TelegramServiceTests.Webhook_IgnoresUpdatesFromUnauthorizedUser` |
| Missing `AllowedUserId` config ignores everything | `TelegramServiceTests.Webhook_IgnoresAllUpdatesWhenAllowedUserIdIsNotConfigured` |
| Missing / wrong webhook secret → 401, service not called | `TelegramControllerTests.Webhook_RejectsMissingOrInvalidSecret` |
| Secret not configured → 401 for every call | `TelegramControllerTests.Webhook_RejectsEverythingWhenSecretIsNotConfigured` |
| Document upload saved with path stripped (`../../escape.jpg` → `escape.jpg` inside the album) | `TelegramServiceTests.Webhook_SavesDocumentWithPathStrippedFromItsFileName` |
| Multiple albums: `/shoot a` → photo → `/shoot b` → photo lands in `a/` and `b/` | `TelegramServiceTests.Webhook_SavesPhotosIntoTheActiveAlbumAndSwitchesAlbums` |
| Active album is separate per chat | `TelegramServiceTests.Webhook_KeepsActiveAlbumsSeparatePerChat` |
| Largest photo size (last item of `photo[]`) is downloaded | `TelegramServiceTests.Webhook_DownloadsTheLargestPhotoSize` |
| Download failure → failure reply, no file | `TelegramServiceTests.Webhook_RepliesWithFailureWhenDownloadFails` |



### Automated Wave 3 coverage (added 2026-12-21)

Unit and controller tests on in-memory SQLite (the real migrations are applied) and a temporary storage folder.

| Area | Tests |
|---|---|
| Storage: round-trip, missing file, delete, keys escaping the root rejected | `LocalPhotoStorageTests` (7) |
| Schema: case-insensitive unique album name (normalized, accent-aware), `file_unique_id` unique per album, cascade delete | `SyDbContextTests` (4) |
| Album names sanitized; active album per chat, survives a new context (restart), same name in another case reuses the album | `AlbumNamesTests` (4), `AlbumStoreTests` (5) |
| Telegram → DB: photo row, PNG document, same-named documents don't overwrite, non-image documents rejected, duplicate delivery stored once, DB failure removes the file, photo after restart lands in the chosen album | `TelegramServiceTests` (+8 new) |
| Public API: `default`/empty albums hidden, public `/shoot` names, ordering, cover photo, 404s, content type + cache header, missing file → 404 | `AlbumQueryServiceTests` (5), `AlbumApiControllerTests` (6) |

### Automated Wave 4 coverage (added 2026-12-21)

| Area | Tests |
|---|---|
| Photo processing: max sizes, panorama aspect, no upscale, EXIF orientation, EXIF/GPS/XMP removed and ICC kept, transparent PNG → white JPEG, garbage rejected, pixel limit | `SkiaPhotoProcessorTests` (13; also rotation direction and reduced-scale JPEG decoding) |
| Telegram: only display + `_thumb` stored (no original), PNG document stored as JPEG, processing failure, >20 MB document rejected without `getFile`, DB failure removes both files | `TelegramServiceTests` (+4 new, harness uses real JPEG bytes), `TelegramRequestTests` (+1) |
| API: thumbnail endpoint (with legacy fallback and 404), cover URL is the thumbnail, `thumbnailUrl`/`width`/`height` in photo DTOs | `AlbumQueryServiceTests` (+3), `AlbumApiControllerTests` (+4) |
| Frontend service: URL joining with trailing slash, prefixing, 404 → null, errors | `AlbumService.test.ts` (5) |
| Frontend UI: São Paulo date (02:30Z case), singular/plural, home section (max 6, "Ver todos", hidden on error/empty), card link | `format.test.ts` (4), `AlbumsSection.test.tsx` (5) |
| Frontend pages: album photos + back link + WhatsApp CTA + title, not found (API null and `/albums/abc` without fetching), error; unknown route → home; navbar links; homepage section order and no Instagram gallery; footer `#contact`; hash scroll; Hero scroll cue | `AlbumPage.test.tsx` (4), `App.test.tsx`, `Hero.test.tsx` (1) |

### Testable now

- Backend unit tests in `sy_api/Tests`.
- API startup and route smoke tests, including `/api/albums`, `/api/albums/{id}/photos`, `/api/photos/{id}/content` and `/api/photos/{id}/thumbnail`.
- Frontend build validation.
- Automated frontend checks for album pages, WhatsApp CTAs, consent storage, consent UI and GA4 event handling.

### Partially testable (depends on external setup)

- Retained Instagram backend routes (valid account/token required); these do not supply the website's visible portfolio gallery.
- Telegram webhook integration (ngrok + real Telegram updates required). Wave 3 manual check: `/shoot portfolio-teste`, one photo and one PNG sent as a file → `GET /api/albums` lists one album without its name, and both photo URLs open in the browser.

### Manual verification still pending (implementation exists)

- Real Telegram end-to-end for Wave 4: send a large image as a file (≤ 20 MB) and a phone portrait; verify the stored variants are ≤ 2048 px and `_thumb` ≤ 600 px, contain no GPS metadata, appear in the portfolio, and zoom works on a phone.
- Full CI/CD test gates.

## Manual Local Integration Validation — 2026-10-08

These results were reported and verified by the developer on their Windows machine using `develop`, real Instagram credentials, and a real Telegram bot through ngrok. The automated tests and frontend build listed in the 2026-08-21 baseline were not rerun during this session.

| Check | Result |
|---|---|
| API starts with the HTTP profile on port 5033 | PASS |
| Swagger `GET /instagram/posts` returns actual post data | PASS |
| Telegram `getMe` with the existing bot token | PASS |
| Webhook registration using ngrok HTTPS and the configured secret | PASS |
| `/shoot test` receives the album-selection reply | PASS |
| One regular Telegram photo receives `Photo saved.` and exists in the default output folder | PASS |
| `Telegram:PhotoStoragePath` configured to `%LOCALAPPDATA%\SyPortfolio\photos` through User Secrets | PASS |
| API restarted, `/shoot test` reselected, and another photo uploaded | PASS |
| New uploaded JPG exists under `%LOCALAPPDATA%\SyPortfolio\photos\test` | PASS |

Repeat the folder setup, restart, and file-presence check using the [README instructions](../README.md#local-telegram-photo-folder-windows). The album selection resets on restart; changing the base folder does not migrate earlier uploads.

This paragraph records what was unverified in the 2026-10-08 session; it is not current implementation status. Album persistence and Telegram album display were implemented later in Waves 3 and 4. Instagram gallery display is not part of the current website.

Update 2026-12-21: unauthorized-user rejection, invalid webhook-secret behavior, document uploads and multiple albums are now covered by automated tests (see table above), and invalid-secret rejection (401) was confirmed against the running API. Optional manual confirmation with real Telegram: send a photo from a second Telegram account (expect no reply, no file) and send a photo as a file/document (expect `Photo uploaded successfully.`).

## Standard PR Test Checklist

Run this checklist before and after merging PRs.

### Backend

- [ ] `dotnet build sy_api/sy_api.slnx`
- [ ] `dotnet test sy_api/Tests/Tests.csproj`
- [ ] Start API locally and verify Swagger JSON returns 200.

### Frontend

- [ ] `npm run build` in `sy_website`
- [ ] `npm run dev` smoke check for runtime UI loading
- [ ] Verify key pages/components render without console errors

### Contract / Integration

- [ ] Verify frontend API base URL points to the intended backend
- [ ] Verify album list, album photos, image content/thumbnail, and SPA deep-link fallback
- [ ] Verify Telegram webhook returns 401 without the secret header and 200 with the correct one (never 500)
- [ ] Verify GA4 consent states and event delivery on a test property before production

### External Integrations (when relevant)

- [ ] Optional: Instagram backend read routes with a valid account/token; not a frontend gallery test
- [ ] Telegram webhook end-to-end via ngrok
- [ ] GA4 DebugView and Tag Assistant on pre-production; do not use the production property for local testing

## Merge Update Log

Add one line per merged PR:

- 2026-08-06 - PR #2 merged to `develop`; Wave 1 review fixes integrated; baseline tests re-run (backend tests, frontend build, API smoke).
- 2026-12-21 - PR #10 (`wave-2-finish`) squash-merged to `main`: webhook secret uses constant-time compare and returns 401; `TelegramService` depends on `ITelegramClient`; 17 new Telegram tests; backend build + 28 tests + API smoke re-run.
- 2026-12-21 - `wave-3-persistence` (not yet merged): SQLite/EF Core album schema, DB-backed active album, Telegram uploads recorded with dedup and cleanup, public album API; backend build + 67 tests + API smoke re-run; final-review fixes: concurrent duplicate reply, UTC timestamps, DB folder creation.
- 2026-12-21 - `wave-3-persistence` PR #11 review fixes: /shoot, duplicate check and cleanup failures reply instead of returning 500; duplicates checked per album; accent-aware album names; photo removal documented; 74 tests.
- 2026-12-21 - `wave-4-albums` (not yet merged): optimized photo variants (display/thumbnail, metadata stripped, originals discarded), thumbnail API, albums on the site (home section, `/albums`, `/albums/:id`), frontend tests; backend 98 tests, frontend 27 tests, build, lint and runtime smoke; final-review fixes: SkiaSharp instead of ImageSharp (Release build needed a license key), reduced-scale decoding (45 MP peak 80 MB), scroll fixes, proportional album grid.
- 2026-12-21 - `fix/minor-followups` (not yet merged): album name cap (100), atomic photo saves, race-safe reads, SQLite URI sources, cancelled requests answered 499 without error logs, consistent album date, not-found title, strict album ids, keyboard zoom, footer aria-labels, Hero cue fallback, brand scroll; Microsoft.OpenApi 2.13.0 (advisory fixed) and npm audit fix (0 vulnerabilities); backend 111 tests, frontend 39 tests, Release build, lint, build and runtime smoke.
