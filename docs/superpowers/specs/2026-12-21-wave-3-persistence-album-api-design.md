# Wave 3 — Persistence & Album API (design)

> Date: 2026-12-21 · Branch: `wave-3-persistence` (based on `wave-2-finish`, PR #10)
> Source plan: `markdowns/project-review-and-action-plan.md`, Wave 3.

## Intent and why

SY Photography's website is a **public portfolio for prospective clients**. The photographer creates albums by sending photos to the Telegram bot (`/shoot <album>` + photos). Today those files only land on disk; nothing records them and the website cannot see them.

Wave 3 makes every Telegram upload a **durable, queryable record** and exposes a **read-only public API** so the site (Wave 4) can show albums and photos. Visitors only browse and zoom; nothing on the site edits or deletes.

## Goals

1. Persist albums (`Photoshoot`) and photos (`Photo`) in a database.
2. Persist the active album per Telegram chat (survives API restarts; replaces the in-memory `CurrentAlbumStore`).
3. Public read API:
   - `GET /api/albums`
   - `GET /api/albums/{id}/photos`
   - `GET /api/photos/{id}/content` (streams the image)
4. Put file I/O behind an `IPhotoStorage` abstraction (local disk now; S3/Azure Blob later without changing the service or API).
5. Stop documents with the same file name from overwriting each other.

## Non-goals

- Website UI for albums (Wave 4).
- Thumbnails / resized variants (approach C, deferred; the storage abstraction must not prevent adding them later).
- Editing, deleting or hiding albums/photos — neither from the site nor via a Telegram command. Removing a wrong upload is manual for now.
- A separate, human-friendly public title per album (e.g. a future `/title` command). Possible later as a nullable column without breaking the API.
- Importing files already on disk from earlier manual tests.
- Paging, search, authentication for read endpoints, production DB/hosting choice (Wave 6).

## Anti-goals (would be a failure even if it works)

- Exposing **client identity** publicly: no client/location fields, and the internal album name from `/shoot` never appears in any public response (also not in photo URLs — they use photo ids, not storage keys).
- Serving **any file that is not a registered photo** (no directory browsing, no path-based access, no path traversal).
- Showing **accidental uploads** publicly: photos sent without `/shoot` (album `default`) and albums with no photos must not appear.
- Serving non-image files (PDF, ZIP…) from a public portfolio.

## Constraints

- .NET 10, existing layering: `API` → `Service` → `Infrastructure` (`Service` references `Infrastructure`; `Infrastructure` references nothing). New persistence and storage code goes in **Infrastructure** so `Service` can use it without a circular reference.
- Secrets/paths via configuration + User Secrets (Wave 0 rules). No machine paths committed.
- Telegram webhook behavior from Wave 2 stays frozen: secret check → 401, whitelist → silent 200, reply texts. Existing tests that assert those behaviors keep passing. Tests that assert what this design replaces are **rewritten** (my call): `CurrentAlbumStoreTests` (store moves to the DB; keep its sanitization cases against wherever sanitization lives), the `TelegramServiceTests` constructor/helpers (`FilesIn` reads through storage/DB), the document test (now `{album}/{guid}.jpg` with `OriginalFileName = "escape.jpg"`, and its payload gains `mime_type: image/jpeg`).
- Restore may need `--source https://api.nuget.org/v3/index.json` on this machine (private feed with expired token).

## Approaches considered (serving images)

| | Approach | Trade-off |
|---|---|---|
| A | Static-file middleware over the storage folder (`/media/{album}/{file}`) | Simplest/fastest, but exposes the folder directly (bypasses DB, any file in it is reachable) and ties the site to local disk. |
| **B** | **Streaming endpoint `GET /api/photos/{id}/content` reading through `IPhotoStorage`** | Only DB-registered photos are servable; storage backend swappable; slightly more code. |
| C | B + thumbnails generated on upload (ImageSharp) | Fast grids for 10–20 MB originals; new dependency (Six Labors split licence) and more upload logic. |

**Chosen: B** (by the user). Database: **SQLite via EF Core** (my call: one file is enough for this volume; swapping the EF provider in Wave 6 is cheap).

## Design

### Data model (EF Core, SQLite)

- **Photoshoot** — `Id` (int PK), `Name` (sanitized album name, unique, case-insensitive), `CreatedAt` (UTC, first `/shoot`).
  - **`Name` is internal only** (user decision): it is what the photographer types in `/shoot` and may contain client names, so it is **never returned by the public API**. Publicly an album is identified by its `Id`; the site (Wave 4) builds the visible label from it (e.g. "Álbum 12"). Ids can have gaps (hidden `default`/empty albums) — accepted.
  - The handbook's `Client`/`Location` fields are **dropped** (public portfolio; nothing would populate them). `Date` = `CreatedAt`.
- **Photo** — `Id` (int PK), `PhotoshootId` (FK, cascade), `StorageKey` (relative key, e.g. `wedding-ana/3f2c….jpg`, unique), `OriginalFileName` (nullable; document name as sent), `ContentType` (`image/jpeg` | `image/png` | `image/webp`), `SizeBytes`, `UploadedAt` (UTC), `TelegramFileUniqueId` (unique index).
  - **Dedup (my call):** Telegram re-delivers an update when the webhook times out or returns 5xx, and large originals make that likely. Before downloading, skip (and reply as saved) if a `Photo` with the same `file_unique_id` exists; the unique index is the backstop. Requires adding `file_unique_id` to `TelegramPhotoSize` and `TelegramDocument`.
- **ChatAlbum** — `ChatId` (string PK, Telegram chat id), `PhotoshootId` (FK), `UpdatedAt`. One active album per chat.

An initial EF migration is committed; the API applies pending migrations at startup.

### Telegram flow changes (`TelegramService`)

- `/shoot <name>`: sanitize (existing rules), **upsert** `Photoshoot` by name, upsert `ChatAlbum` for the chat. Reply unchanged (`📷 Album set to: …`).
- Photo/document with no active album → album `default` (created on demand), as today.
- **Photo**: download largest size (as today) → `IPhotoStorage.SaveAsync(key = "{album}/{guid}.jpg")` → insert `Photo` (`image/jpeg`).
- **Document**: accept only `image/jpeg`, `image/png`, `image/webp` (read Telegram's `document.mime_type`; add it to `TelegramDocument`). Otherwise reply that only JPG/PNG/WEBP are accepted and save nothing. Stored as `{album}/{guid}{ext}`; original name kept in `OriginalFileName` → no overwrites.
- Order: save file, then insert row. If the insert fails, delete the file and reply with the failure message.
- Replies (`📸 Photo saved.`, `✅ Photo uploaded successfully.`, failure texts) unchanged.

### Storage (`IPhotoStorage`, Infrastructure)

```
Task SaveAsync(string key, Stream content, CancellationToken ct)
Task<Stream?> OpenReadAsync(string key, CancellationToken ct)   // null if missing
Task DeleteAsync(string key, CancellationToken ct)
```

`LocalPhotoStorage` roots at `Telegram:PhotoStoragePath` (existing fallback `AppContext.BaseDirectory/photo-storage`). Every key is resolved to a full path and **rejected if it falls outside the root**. Thumbnails later = another key convention, no interface break.

### Public read API

- `GET /api/albums` → `200` with an array ordered by `CreatedAt` descending:
  `{ id, createdAt, photoCount, coverPhotoUrl }` — **no `name`**.
  Excludes album `default` and albums with 0 photos. Cover = first uploaded photo.
- `GET /api/albums/{id}/photos` → `200` with `{ id, url, uploadedAt }[]` ordered by `UploadedAt` ascending; `404` if the album doesn't exist or is excluded (`default`/empty).
- `GET /api/photos/{id}/content` → streams the file with its `ContentType`, `Cache-Control: public, max-age=31536000, immutable` (photos never change). `404` if the row or file is missing, **or if the photo belongs to `default`**.
- URLs returned are relative (`/api/photos/{id}/content`); the site prefixes `VITE_API_URL`.
- Errors follow Wave 1 style (logged + `Problem()`), no exception text leaked.

### Configuration

- `ConnectionStrings:SyDatabase` (new). Empty/unset → `Data Source={AppContext.BaseDirectory}/sy.db` (mirrors the storage fallback). README/PROJECT_DOCUMENTATION show a User Secrets example under `%LOCALAPPDATA%\SyPortfolio\sy.db`.

### Tests

- Storage: save/read/delete round-trip; traversal keys (`../x`, absolute paths) rejected.
- TelegramService (SQLite in-memory + temp storage): `/shoot` upsert (same name twice → one album), active album survives a new service/context instance, photo → row + file, document image → row with `OriginalFileName`, same-named documents don't overwrite, non-image document rejected, DB failure removes the file, existing Wave 2 cases keep passing.
- Album endpoints: ordering, `default`/empty excluded, 404s, content type + cache header on content endpoint, and the internal album name never appears in any response body.

### Docs

Update the action plan (Wave 3 checklist + status), testing checklist, README (DB connection string), PROJECT_DOCUMENTATION (album API contract — closes doc gap D1's "album read API unspecified").

## Left to the builder

- EF package versions (10.0.x matching the runtime), migration tooling (`dotnet-ef` local tool manifest is fine).
- Exact class/namespace names, DbContext location under `Infrastructure/Persistence`, DTO shapes beyond the fields above.
- Whether `CurrentAlbumStore`'s sanitization moves to a shared helper or stays where it is.
- Logging detail.
