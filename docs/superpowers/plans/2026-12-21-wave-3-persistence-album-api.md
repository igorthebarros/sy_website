# Wave 3 — Persistence & Album API Implementation Plan

> **Archive status:** Wave 3 is implemented on `main`. This is the original execution plan; unchecked task boxes are historical tracking, not current work items. See [the testing checklist](../../../markdowns/testing-checklist.md) for current verification.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Record every Telegram upload in a SQLite database and expose a read-only public album API that serves photos by id and uses the photographer-approved `/shoot` name as the public album title (decision updated 2026-12-27).

**Architecture:** EF Core `SyDbContext` and an `IPhotoStorage` (local disk) live in `Infrastructure`. `Service` gets a DB-backed `IAlbumStore` (active album per chat) and an `IAlbumQueryService` (public read model). `TelegramService` writes files through storage and rows through the context. Two new controllers in `API` (`AlbumsController`, `PhotosController`) serve the public endpoints.

**Tech Stack:** .NET 10, ASP.NET Core controllers, EF Core 10.0.0 + `Microsoft.EntityFrameworkCore.Sqlite` (cached locally), `dotnet-ef` 10.0.0 (installed globally), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-21-wave-3-persistence-album-api-design.md`

## Global Constraints

- Layering: `API` → `Service` → `Infrastructure`. `Infrastructure` references no other project.
- EF packages pinned to `10.0.0`. Add packages with `--no-restore`, then restore from nuget.org only: `dotnet restore sy_api/sy_api.slnx --source https://api.nuget.org/v3/index.json`. Build and test with `--no-restore`.
- The `/shoot` name (`Photoshoot.Name`) is included as the public title in album listings. Storage keys never appear in public responses; photo URLs use integer ids.
- Album `default` and albums with 0 photos are invisible publicly: omitted from listings, `404` on their photos endpoint, `404` on the content of their photos.
- Accepted image types: `image/jpeg` → `.jpg`, `image/png` → `.png`, `image/webp` → `.webp`. Telegram "photo" uploads are always `image/jpeg`.
- Storage key format: `{sanitizedAlbumName}/{Guid:N}{ext}`.
- Content responses: `Cache-Control: public, max-age=31536000, immutable`.
- Wave 2 behavior is frozen: webhook secret → 401; unauthorized sender → silent 200 with no calls; reply texts `📷 Album set to: {name}`, `📸 Photo saved.`, `⚠️ Failed to save the photo.`, `✅ Photo uploaded successfully.`, `⚠️ Failed to save the uploaded file.`.
- New reply text for rejected documents: `⚠️ Only JPG, PNG or WEBP images are accepted.`
- Config key `ConnectionStrings:SyDatabase`. Empty or unset → `Data Source={AppContext.BaseDirectory}/sy.db`.
- All timestamps are `DateTime` in UTC (SQLite cannot order `DateTimeOffset`).
- Commits are authored by the repo-local identity (personal account) and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **A photo whose file was removed by hand** (the only removal path in this wave) → content endpoint returns `404`, not `500`. Test in Task 5.
2. **The same Telegram update delivered twice** (webhook timeout or 5xx retry) → exactly one `Photo` row and one file; the second delivery still gets the success reply. Test in Task 4.
3. **`/shoot Casamento` then `/shoot casamento`** → one album, not two. Test in Task 3.
4. **A key that escapes the storage root** (`../x`, `..\x`, absolute path) → `LocalPhotoStorage` throws instead of touching the disk. Test in Task 1.
5. **API restart between `/shoot` and the photo** → the photo still lands in the chosen album (active album read from the DB through a new context). Test in Task 3.

---

### Task 1: Photo storage abstraction

**Files:**
- Create: `sy_api/Infrastructure/Storage/IPhotoStorage.cs`
- Create: `sy_api/Infrastructure/Storage/LocalPhotoStorage.cs`
- Test: `sy_api/Tests/LocalPhotoStorageTests.cs`

**Interfaces:**
- Produces:
  - `interface IPhotoStorage { Task SaveAsync(string key, Stream content, CancellationToken ct = default); Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default); Task DeleteAsync(string key, CancellationToken ct = default); }`
  - `class LocalPhotoStorage(string rootPath) : IPhotoStorage`. It creates subfolders on save. `OpenReadAsync` returns `null` when the file is missing. `DeleteAsync` does nothing when the file is missing. Any key whose resolved full path is not under the root throws `ArgumentException`.

- [ ] **Step 1: Write the failing tests** (temp root per test, deleted in `Dispose`)
  - `SaveThenOpenRead_ReturnsSameBytes`: save `"album/a.jpg"` with bytes `{1,2,3}` → reading back gives `{1,2,3}`; the file exists at `{root}/album/a.jpg`.
  - `OpenRead_ReturnsNull_WhenMissing`: `Assert.Null(await storage.OpenReadAsync("album/missing.jpg"))`.
  - `Delete_RemovesFile_AndIgnoresMissing`: save, delete → `OpenReadAsync` is null; deleting again does not throw.
  - `[Theory] RejectsKeysOutsideRoot(string key)` with `"../escape.jpg"`, `"..\\escape.jpg"`, `"album/../../escape.jpg"`, and `Path.Combine(Path.GetTempPath(), "abs.jpg")` (built in the test body) → `SaveAsync` and `OpenReadAsync` throw `ArgumentException`, and no file appears outside the root.
- [ ] **Step 2: Run and see it fail** — `dotnet test sy_api/Tests/Tests.csproj --no-restore --filter FullyQualifiedName~LocalPhotoStorageTests`. Expected: compile error, `LocalPhotoStorage` not found.
- [ ] **Step 3: Implement** `IPhotoStorage` and `LocalPhotoStorage`. Guard: `Path.GetFullPath(Path.Combine(root, key))` must start with `Path.GetFullPath(root)` plus a trailing separator (ordinal ignore-case on Windows).
- [ ] **Step 4: Run** the same filter. Expected: all pass.
- [ ] **Step 5: Commit** — `feat(storage): add IPhotoStorage with local disk implementation`

### Task 2: Database model, migration and startup wiring

**Files:**
- Modify: `sy_api/Infrastructure/Infrastructure.csproj` (add `Microsoft.EntityFrameworkCore.Sqlite` 10.0.0)
- Modify: `sy_api/API/API.csproj` (add `Microsoft.EntityFrameworkCore.Design` 10.0.0, `PrivateAssets=all`)
- Create: `sy_api/Infrastructure/Persistence/Photoshoot.cs`, `Photo.cs`, `ChatAlbum.cs`, `SyDbContext.cs`
- Create: `sy_api/Infrastructure/Persistence/Migrations/*` (generated)
- Modify: `sy_api/API/Program.cs`, `sy_api/API/appsettings.json`
- Test: `sy_api/Tests/TestDatabase.cs`, `sy_api/Tests/SyDbContextTests.cs`

**Interfaces:**
- Consumes: `IPhotoStorage`, `LocalPhotoStorage` (Task 1).
- Produces (namespace `Infrastructure.Persistence`):
  - `Photoshoot { int Id; string Name; DateTime CreatedAt; List<Photo> Photos }`. `Name` is required, unique, `UseCollation("NOCASE")`.
  - `Photo { int Id; int PhotoshootId; Photoshoot Photoshoot; string StorageKey; string? OriginalFileName; string ContentType; long SizeBytes; DateTime UploadedAt; string TelegramFileUniqueId }`. `StorageKey` and `TelegramFileUniqueId` are unique. The FK cascades on delete.
  - `ChatAlbum { string ChatId (PK); int PhotoshootId; Photoshoot Photoshoot; DateTime UpdatedAt }`.
  - `SyDbContext(DbContextOptions<SyDbContext>)` with `DbSet<Photoshoot> Photoshoots`, `DbSet<Photo> Photos`, `DbSet<ChatAlbum> ChatAlbums`.
  - Test helper `TestDatabase : IDisposable`. It owns an open `SqliteConnection("DataSource=:memory:")`, applies `Database.Migrate()` once, and exposes `SyDbContext CreateContext(params IInterceptor[] interceptors)`, which returns a new context on the same connection.
  - DI in `Program.cs`: `AddDbContext<SyDbContext>(UseSqlite(connectionString))` using the fallback rule from Global Constraints; `AddSingleton<IPhotoStorage>(new LocalPhotoStorage(storageRoot))`, where `storageRoot` is the existing `Telegram:PhotoStoragePath` rule (empty → `{AppContext.BaseDirectory}/photo-storage`); `Database.Migrate()` in a scope after `Build()`.

- [ ] **Step 1: Add packages** (`dotnet add … package … --version 10.0.0 --no-restore`), then restore with the nuget.org-only command. Expected: restore succeeds.
- [ ] **Step 2: Write the failing tests** in `SyDbContextTests` using `TestDatabase`:
  - `PhotoshootName_IsUniqueCaseInsensitive`: adding `"Casamento"` and then `"casamento"` makes the second `SaveChanges` throw `DbUpdateException`.
  - `TelegramFileUniqueId_IsUnique`: two photos with the same id → `DbUpdateException`.
  - `DeletingPhotoshoot_CascadesToPhotos`: delete the album → `Photos.Count() == 0`.
- [ ] **Step 3: Run and see it fail** (filter `SyDbContextTests`). Expected: compile errors.
- [ ] **Step 4: Implement the entities and `SyDbContext`** (fluent config in `OnModelCreating`). Generate the migration: `dotnet ef migrations add InitialAlbums --project sy_api/Infrastructure --startup-project sy_api/API --output-dir Persistence/Migrations`.
- [ ] **Step 5: Wire `Program.cs`** and add `"ConnectionStrings": { "SyDatabase": "" }` to `appsettings.json`.
- [ ] **Step 6: Run** the filter, then the full suite. Expected: the new tests pass and the 28 existing tests still pass.
- [ ] **Step 7: Commit** — `feat(db): add SQLite album schema, initial migration and startup wiring`

### Task 3: DB-backed active album per chat

**Files:**
- Create: `sy_api/Service/Services/AlbumNames.cs` (sanitizer moved out of `CurrentAlbumStore`, plus the `Default` constant)
- Create: `sy_api/Service/Services/AlbumStore.cs`
- Delete: `sy_api/Service/Services/CurrentAlbumStore.cs`, `sy_api/Tests/CurrentAlbumStoreTests.cs`
- Modify: `sy_api/API/Program.cs` (register `IAlbumStore` as scoped; remove the `ICurrentAlbumStore` singleton)
- Test: `sy_api/Tests/AlbumNamesTests.cs`, `sy_api/Tests/AlbumStoreTests.cs`

**Interfaces:**
- Consumes: `SyDbContext`, `Photoshoot`, `ChatAlbum` (Task 2).
- Produces:
  - `static class AlbumNames { const string Default = "default"; static string Sanitize(string? name) }`, with the same rules as the current `CurrentAlbumStore.SanitizeAlbumName`.
  - `interface IAlbumStore { Task<Photoshoot> SetActiveAlbumAsync(string chatId, string albumName, CancellationToken ct = default); Task<Photoshoot> GetActiveAlbumAsync(string chatId, CancellationToken ct = default); }`
  - `class AlbumStore(SyDbContext db) : IAlbumStore`.
    - `SetActiveAlbumAsync` sanitizes the name, upserts the `Photoshoot` (case-insensitive match; `CreatedAt = UtcNow` only on insert) and upserts the `ChatAlbum`.
    - `GetActiveAlbumAsync` returns the chat's album. With none, it returns the `default` album, creating it on demand.

- [ ] **Step 1: Write the failing tests**
  - `AlbumNamesTests` is the old `CurrentAlbumStoreTests` theory moved over: `("wedding-2026","wedding-2026")`, `("../private","-private")`, `("family/photos","family-photos")`, `("   ","default")` → `AlbumNames.Sanitize(input) == expected`.
  - `AlbumStoreTests` (`TestDatabase`):
    - `SetActiveAlbum_CreatesAlbumAndReturnsSanitizedName`: `"../wedding"` → `Name == "-wedding"`, one row.
    - `SetActiveAlbum_SameNameDifferentCase_ReusesAlbum`: `"Casamento"` then `"casamento"` → one `Photoshoot`, same `Id`.
    - `GetActiveAlbum_WithoutShoot_ReturnsDefaultAlbum`: `Name == "default"`; called twice → one `default` row.
    - `ActiveAlbum_SurvivesNewContext`: set via context A, read via a new context B from the same `TestDatabase` → same album `Id`.
    - `ActiveAlbum_IsPerChat`: chat `"1"` → `a`, chat `"2"` → `b`; each reads its own.
- [ ] **Step 2: Run and see it fail** (filter `AlbumStoreTests|AlbumNamesTests`).
- [ ] **Step 3: Implement** `AlbumNames` and `AlbumStore`, delete `CurrentAlbumStore`, update DI. `TelegramService` will not compile until Task 4: temporarily switch it to `IAlbumStore` (await `SetActiveAlbumAsync`, use `.Name` for the reply and the folder) so the build stays green.
- [ ] **Step 4: Run the full suite.** Expected: all pass. `TelegramServiceTests` may need its constructor helper switched to `new AlbumStore(db.CreateContext())` in this step.
- [ ] **Step 5: Commit** — `feat(albums): persist active album per chat in the database`

### Task 4: TelegramService writes through storage and database

**Files:**
- Modify: `sy_api/Service/Domain/Entities/TelegramRequest.cs` (add `[JsonPropertyName("file_unique_id")] string FileUniqueId` to `TelegramPhotoSize` and `TelegramDocument`; add `[JsonPropertyName("mime_type")] string? MimeType` to `TelegramDocument`)
- Modify: `sy_api/Service/Services/TelegramService.cs`
- Modify: `sy_api/Tests/TelegramServiceTests.cs`, `sy_api/Tests/TelegramRequestTests.cs` (assert the new fields deserialize)

**Interfaces:**
- Consumes: `IPhotoStorage` (Task 1), `SyDbContext`, `Photo` (Task 2), `IAlbumStore`, `AlbumNames` (Task 3), `ITelegramClient` (existing).
- Produces: constructor `TelegramService(ILogger<TelegramService>, ITelegramClient, IAlbumStore, SyDbContext, IPhotoStorage, IConfiguration)`. `ITelegramService.Webhook(TelegramRequest)` is unchanged. `TelegramService` no longer reads `Telegram:PhotoStoragePath`.

Flow per file (photo = largest size, `image/jpeg`; document = its `mime_type`):
1. Document whose `mime_type` is missing or not in the accepted list → reply `⚠️ Only JPG, PNG or WEBP images are accepted.` and stop (no download).
2. If a `Photo` with that `TelegramFileUniqueId` exists → send the normal success reply and stop (no download, no row).
3. `getFile` → download bytes → `storage.SaveAsync("{album.Name}/{Guid:N}{ext}")` → insert `Photo` (`OriginalFileName` = the document name after `Path.GetFileName`, null for photos; `SizeBytes` = bytes length; `UploadedAt = UtcNow`).
4. If the insert throws → `storage.DeleteAsync(key)` and send the failure reply. If the download throws → failure reply, nothing stored.

- [ ] **Step 1: Rewrite the test harness.** It builds the service with a `TestDatabase` context, a `LocalPhotoStorage` on a temp root and the existing `FakeTelegramClient`. `FilesIn(album)` lists `{root}/{album}`. Payload helpers set `FileUniqueId` (`"u-" + fileId`), and `DocumentUpdate` gets a `mimeType` parameter defaulting to `"image/jpeg"`. All existing Wave 2 tests stay, with these assertions changed:
  - `Webhook_SavesDocumentWithPathStrippedFromItsFileName`: one file in `docs/`, whose name matches `^[0-9a-f]{32}\.jpg$`; the `Photo` row has `OriginalFileName == "escape.jpg"`; nothing exists outside the root.
- [ ] **Step 2: Add failing tests**
  - `Webhook_PhotoCreatesRowInActiveAlbum`: `/shoot album-a` + photo → one `Photo` with `ContentType == "image/jpeg"`, `StorageKey` starting `album-a/`, `OriginalFileName == null`, `SizeBytes > 0`.
  - `Webhook_SameNamedDocumentsDoNotOverwrite`: two documents named `same.jpg` with different file ids → 2 files, 2 rows.
  - `[Theory] Webhook_RejectsNonImageDocuments(string? mime)` with `"application/pdf"`, `null` → reply contains `Only JPG, PNG or WEBP`; no `getFile` call; 0 rows; no files.
  - `Webhook_PngDocumentStoredWithPngExtension`: `image/png` → key ends `.png`, `ContentType == "image/png"`.
  - `Webhook_DuplicateDeliveryIsStoredOnce`: the same photo update twice → 1 row, 1 file, exactly one `getFile` call, two `Photo saved.` replies.
  - `Webhook_DatabaseFailureRemovesFileAndReportsFailure`: the context is created with a `SaveChangesInterceptor` that throws on `SavingChangesAsync` (only after `/shoot` has run, using a separate context instance for the store) → no files under the album, reply contains `Failed to save the photo.`
  - `Webhook_PhotoAfterRestartLandsInChosenAlbum`: `/shoot keep` through service instance 1, then the photo through service instance 2 built on new contexts → file under `keep/`.
- [ ] **Step 3: Run and see the new tests fail** (filter `TelegramServiceTests`).
- [ ] **Step 4: Implement** the flow above in `TelegramService`. Keep the authorization, `/shoot` and reply logic unchanged.
- [ ] **Step 5: Run the full suite.** Expected: all pass.
- [ ] **Step 6: Commit** — `feat(telegram): store uploads via IPhotoStorage and record photos in the database`

### Task 5: Public album API

**Files:**
- Create: `sy_api/Service/Services/AlbumQueryService.cs`
- Create: `sy_api/API/DTOs/AlbumDTO.cs`
- Create: `sy_api/API/Controllers/AlbumsController.cs`, `sy_api/API/Controllers/PhotosController.cs`
- Modify: `sy_api/API/Program.cs` (register `IAlbumQueryService` as scoped)
- Test: `sy_api/Tests/AlbumQueryServiceTests.cs`, `sy_api/Tests/AlbumApiControllerTests.cs`

**Interfaces:**
- Consumes: `SyDbContext`, `Photoshoot`, `Photo` (Task 2), `AlbumNames.Default` (Task 3), `IPhotoStorage` (Task 1).
- Produces:
  - `record AlbumSummary(int Id, DateTime CreatedAt, int PhotoCount, int CoverPhotoId)`, `record PhotoSummary(int Id, DateTime UploadedAt)`, `record PhotoFile(string StorageKey, string ContentType)` (namespace `Service.Services`).
  - `interface IAlbumQueryService { Task<IReadOnlyList<AlbumSummary>> GetPublicAlbumsAsync(CancellationToken ct = default); Task<IReadOnlyList<PhotoSummary>?> GetPublicAlbumPhotosAsync(int albumId, CancellationToken ct = default); Task<PhotoFile?> GetPublicPhotoFileAsync(int photoId, CancellationToken ct = default); }`. `null` means not found or not public.
  - DTOs: `AlbumDto(int Id, DateTime CreatedAt, int PhotoCount, string CoverPhotoUrl)`, `PhotoDto(int Id, string Url, DateTime UploadedAt)`. URL = `/api/photos/{id}/content`.
  - Routes:
    - `GET /api/albums` → `AlbumDto[]`, ordered by `CreatedAt` descending.
    - `GET /api/albums/{id:int}/photos` → `PhotoDto[]`, ordered by `UploadedAt` then `Id`; 404 if not public.
    - `GET /api/photos/{id:int}/content` → file stream with the stored `ContentType` and the `Cache-Control` value from Global Constraints; 404 if not public or `OpenReadAsync` returns null.
  - Errors: catch, log, `Problem(title: …)`, as in `InstagramController`.

- [ ] **Step 1: Write the failing tests**
  - `AlbumQueryServiceTests` (`TestDatabase`; seed albums `default` with 1 photo, `empty` with 0, `older` with 2 photos created yesterday, `newer` with 1 photo created today):
    - `GetPublicAlbums_ExcludesDefaultAndEmpty_NewestFirst`: ids are `[newer, older]`; `older.PhotoCount == 2`; `older.CoverPhotoId` is its earliest-uploaded photo.
    - `GetPublicAlbumPhotos_OrdersByUploadTime`, and returns `null` for the `default` id, the `empty` id and `9999`.
    - `GetPublicPhotoFile_ReturnsNullForPhotoInDefaultAlbum`, and returns key and type for a public photo.
  - `AlbumApiControllerTests` (controllers built directly with a `TestDatabase` context, a `LocalPhotoStorage` on a temp root and a `DefaultHttpContext`):
    - `GetAlbums_ReturnsPublicAlbumNames`: serialize the `Ok` value with `JsonSerializer` → the JSON includes the `/shoot` name and `"coverPhotoUrl":"/api/photos/`, while excluding `default` and empty albums.
    - `GetAlbumPhotos_Returns404ForHiddenAlbum`.
    - `GetPhotoContent_StreamsFileWithTypeAndCacheHeader`: the result is a `FileStreamResult` with `ContentType == "image/png"`; the response header `Cache-Control == "public, max-age=31536000, immutable"`.
    - `GetPhotoContent_Returns404WhenFileMissingOnDisk`: the row exists, the file does not → `NotFoundResult`.
- [ ] **Step 2: Run and see it fail** (filter `AlbumQueryServiceTests|AlbumApiControllerTests`).
- [ ] **Step 3: Implement** the service, DTOs, both controllers and DI.
- [ ] **Step 4: Run the full suite.** Expected: all pass.
- [ ] **Step 5: Commit** — `feat(api): add public album and photo content endpoints`

### Task 6: Documentation and end-to-end verification

**Files:**
- Modify: `README.md` (User Secrets example: `dotnet user-secrets set "ConnectionStrings:SyDatabase" "Data Source=$env:LOCALAPPDATA\SyPortfolio\sy.db" --project ".\sy_api\API\API.csproj"`)
- Modify: `PROJECT_DOCUMENTATION.md` (album API contract: routes, DTO fields including public title, visibility rules; Telegram behavior: accepted types, dedup)
- Modify: `markdowns/project-review-and-action-plan.md` (tick the Wave 3 checklist; status row; issue register Q4 → Done; D1 "album read API unspecified" → Done)
- Modify: `markdowns/testing-checklist.md` (baseline count, Wave 3 coverage table, merge-log line)

- [ ] **Step 1: Full verification** — `dotnet build sy_api/sy_api.slnx --no-restore` (0 errors) and `dotnet test sy_api/Tests/Tests.csproj --no-restore` (all pass; record the count).
- [ ] **Step 2: Runtime smoke** — start the API (`dotnet run --no-build --project sy_api/API/API.csproj --launch-profile http`). Expected: `sy.db` is created at the configured location; `GET /api/albums` → `200 []` on an empty DB; `GET /api/albums/9999/photos` → `404`; `GET /api/photos/9999/content` → `404`. Stop the API.
- [ ] **Step 3: Update the four docs** listed above with the real numbers.
- [ ] **Step 4: Commit** — `docs: record Wave 3 album API and test baseline`
- [ ] **Step 5 (user, optional): Real Telegram check** — `/shoot portfolio-teste` + one photo + one PNG sent as a file → `GET /api/albums` lists one album without its name; both photos open in the browser via their URLs.
