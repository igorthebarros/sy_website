# Testing Checklist

> Last updated: 2026-12-21
> Scope: Current project testability baseline and repeatable PR validation checklist.

## Purpose

This file is the single source of truth for testing status and routines.
Update it every time a PR is merged so the team always knows what is tested, what is partially testable, and what is still blocked.

## Current Baseline (2026-12-21)

### Verified by execution

- Backend build: PASS (`dotnet build sy_api/sy_api.slnx`, 0 errors).
- Backend unit tests: PASS (`dotnet test sy_api/Tests/Tests.csproj`) with 28 passed tests (11 previous + 17 new Telegram service/controller tests).
- API runtime smoke (Development): PASS (`GET /swagger/v1/swagger.json` returned 200).
- Telegram webhook smoke: PASS (`POST /api/telegram/webhook` without the secret header, or with a wrong one, returned 401).
- Frontend production build: last verified 2026-08-21; not rerun on 2026-12-21 (no frontend changes).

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



### Testable now

- Backend unit tests in `sy_api/Tests`.
- API startup and route smoke tests.
- Frontend build validation.
- Frontend-to-backend contract smoke for `GET /instagram/posts`.

### Partially testable (depends on external setup)

- Instagram live integration (valid account/token required).
- Telegram webhook integration (ngrok + real Telegram updates required).

### Not testable yet (missing implementation)

- Album persistence and album read APIs (`/api/albums`, `/api/albums/{id}/photos`).
- Telegram albums UI on frontend.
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

Still unverified in this manual session: unauthorized-user rejection, invalid webhook-secret behavior, document uploads, multiple albums, and frontend display of Instagram data. Album database persistence and displaying Telegram uploads on the site remain unimplemented. These results do not mark the entire Telegram wave complete.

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
- [ ] Verify `GET /instagram/posts` works end-to-end
- [ ] Verify Telegram webhook returns 401 without the secret header and 200 with the correct one (never 500)

### External Integrations (when relevant)

- [ ] Instagram token/account live read test
- [ ] Telegram webhook end-to-end via ngrok

## Merge Update Log

Add one line per merged PR:

- 2026-08-06 - PR #2 merged to `develop`; Wave 1 review fixes integrated; baseline tests re-run (backend tests, frontend build, API smoke).
- 2026-12-21 - `wave-2-finish` (not yet merged): webhook secret uses constant-time compare and returns 401; `TelegramService` depends on `ITelegramClient`; 17 new Telegram tests; backend build + 28 tests + API smoke re-run.
