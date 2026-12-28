# Manual End-to-End Testing Guide

> Current project: Waves 0-4 complete; this guide tests the real Telegram webhook, persistent album/database behavior, processed image files, public APIs, Docker persistence and the React website.

Use this guide on Windows with PowerShell. Do not commit bot tokens, webhook secrets or Telegram sender IDs.

## 1. What the test proves

At the end of this guide, you should have verified:

- Telegram can reach the API through ngrok.
- The webhook secret and authorized sender ID are enforced.
- `/shoot <album>` creates a persistent album.
- Regular photos and image documents are downloaded once and processed into display and thumbnail JPEG files.
- `Photo` and `Photoshoot` rows are written to SQLite.
- Duplicate Telegram deliveries do not create duplicate rows.
- Active album selection survives an API restart.
- Public album and photo API routes work.
- The uploaded album appears on the website.

## 2. Prerequisites

> **Security notice:** The bot token is visible in the screenshot attached to this guide session. Treat it as compromised. Revoke it with `@BotFather` using `/revoke` or `/token`, create a replacement token, and update every local secret, `.env` value and registered webhook before continuing.

Install or have available:

- Docker Desktop, for the recommended test path.
- Or .NET 10 SDK and the existing local API setup.
- ngrok.
- A Telegram bot from BotFather.
- A Telegram account that will send test updates.
- Optional: [DB Browser for SQLite](https://sqlitebrowser.org/) or `sqlite3`.

### Get the bot token from BotFather

The bot token is issued by Telegram's official `@BotFather` account; it is not the webhook secret.

For a new bot:

1. Open Telegram and start a chat with `@BotFather`.
2. Send `/newbot` and follow the prompts to choose a display name and a unique username ending in `bot`.
3. BotFather replies with the bot token. Copy it directly into your local `.env` as `TELEGRAM_BOT_TOKEN`; do not paste it into this guide, source control, screenshots or chat messages.

If you already have a bot:

1. Send `/mybots` to `@BotFather`.
2. Select the bot, open **API Token**, and copy the token.
3. Because the previous token appeared in a screenshot, treat it as compromised: use BotFather's **Revoke current token** action (or `/revoke` and select the bot), then use the newly issued token. The revoked token will stop working.

For Docker Compose, edit the repository-root `.env` file (beside `docker-compose.yml`) and set:

```dotenv
TELEGRAM_BOT_TOKEN=<NEW-BOT-TOKEN-FROM-BOTFATHER>
```

Replace the placeholder with the actual token and remove the angle brackets. Keep the token private. After setting it, recreate the API container from the repository root:

```powershell
docker compose up -d --force-recreate api
```

Determine the bot owner's numeric Telegram sender ID:

You can use `getUpdates` only when no webhook is currently registered for the bot. If `getUpdates` returns:

```text
409 Conflict: can't use getUpdates method while webhook is active
```

first run `getWebhookInfo` to confirm a webhook is active, then temporarily delete it. This is a manual setup step only; re-register it after capturing the IDs.

```powershell
$botToken = "<ROTATED-BOT-TOKEN>"

Invoke-RestMethod `
  -Uri "https://api.telegram.org/bot$botToken/getWebhookInfo"
```

Temporarily delete the webhook:

```powershell
$botToken = "<ROTATED-BOT-TOKEN>"

Invoke-RestMethod `
  -Method Post `
  -Uri "https://api.telegram.org/bot$botToken/deleteWebhook" `
  -Body @{ drop_pending_updates = "false" }
```

Then:

1. Send `/start` or a message to the bot from the account that should be allowed.
2. Call `getUpdates`:

```powershell
$botToken = "<BOT-TOKEN>"
$updates = Invoke-RestMethod `
  -Uri "https://api.telegram.org/bot$botToken/getUpdates"

$updates.result | ForEach-Object {
  [pscustomobject]@{
    UpdateId = $_.update_id
    SenderId = $_.message.from.id
    SenderName = $_.message.from.username
    ChatId = $_.message.chat.id
  }
}
```

If no rows are returned:

1. Make sure the message was sent after the webhook was deleted.
2. Wait a few seconds and call `getUpdates` again.
3. Confirm the bot token belongs to the bot receiving the message.

The first object should look similar to:

```text
UpdateId SenderId SenderName ChatId
-------- -------- ---------- -------
12345678 123456789 username   123456789
```

Copy `SenderId` into `Telegram:AllowedUserId`; copy `ChatId` if you need to inspect or seed a Telegram chat. Private chats normally have the same numeric value for sender and chat.

After recording the IDs, register the webhook again using the ngrok URL and secret from section 5.

### Where to record the IDs

The result contains two separate values:

| Value | Purpose | Where to store it |
|---|---|---|
| `SenderId` | Identifies the Telegram account allowed to control the bot | `Telegram:AllowedUserId` |
| `ChatId` | Identifies the conversation between the bot and that account | No API configuration key is required for normal use; `ChatAlbum` stores it automatically after `/shoot` |

For the local API, store the sender ID in User Secrets from the repository root:

```powershell
$senderId = "<NUMERIC-SENDER-ID>"

dotnet user-secrets set "Telegram:AllowedUserId" "$senderId" `
  --project ".\sy_api\API\API.csproj"

dotnet user-secrets list --project ".\sy_api\API\API.csproj"
```

Do not share or commit the bot token or bot secret. The sender and chat IDs are less sensitive, but should still not be posted in public documentation or screenshots.

For Docker Compose, this is **not a PowerShell command**. It is a line to save in a file named `.env` in the repository root (the same folder as `docker-compose.yml`).

1. In VS Code, open the repository root folder.
2. Create or open the file `.env` next to `docker-compose.yml`.
3. Add this line, replacing the example with the numeric `SenderId` you got from `getUpdates`. Do not include `<` or `>`:

```dotenv
TELEGRAM_ALLOWED_USER_ID=123456789
```

Save the file. Keep it local; `.env` is ignored by Git and must not be committed.

From the repository root, run this PowerShell command so Compose reloads the value:

```powershell
docker compose up -d --force-recreate api
```

The chat ID is discovered automatically from Telegram updates. It is persisted in the `ChatAlbum.ChatId` column after `/shoot` or before the first photo upload. You do not need to add it to User Secrets or `.env`.

Record the sender ID and chat ID. The sender ID must match `Telegram:AllowedUserId`.

---

## 3. Choose a test environment

### Option A - Docker Compose (recommended)

Create or update `.env` in the repository root:

```dotenv
TELEGRAM_BOT_TOKEN=<BOT-TOKEN>
TELEGRAM_ALLOWED_USER_ID=<NUMERIC-SENDER-ID>
TELEGRAM_WEBHOOK_SECRET_TOKEN=<RANDOM-LONG-SECRET>
INSTAGRAM_ACCOUNT_ID=
INSTAGRAM_TOKEN=
PUBLIC_WEB_ORIGIN=http://localhost:8080
WEB_PORT=8080
```

Generate a random secret in PowerShell (works in Windows PowerShell 5.1):

```powershell
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$secret = [BitConverter]::ToString($bytes).Replace("-", "").ToLowerInvariant()
$secret
```

Put the generated value in the repository-root `.env` as `TELEGRAM_WEBHOOK_SECRET_TOKEN`. This is a secret you create, not a value issued by BotFather. The exact same value must be used when registering the Telegram webhook with `setWebhook` later in section 5. Do not include quotes or angle brackets in the `.env` assignment.

Start the stack:

```powershell
docker compose up -d --build
docker compose ps
docker compose logs --tail=50 api
```

Expected:

- API container is `healthy`.
- Web container serves `http://localhost:8080`.
- `GET http://localhost:8080/healthz` returns `{"status":"healthy"}`.
- `GET http://localhost:8080/api/albums` returns `[]` before testing.

For Docker, the database and photo base folder live in the named volume `sy_website_sy-data`:

- Database: `/app/data/sy.db`
- Photos: `/app/data/photos`

### Option B - Local API and website

Set secrets from the repository root:

```powershell
$photoStoragePath = Join-Path $env:LOCALAPPDATA "SyPortfolio\photos"
$databasePath = Join-Path $env:LOCALAPPDATA "SyPortfolio\sy.db"

New-Item -ItemType Directory -Force -Path $photoStoragePath | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path $databasePath) | Out-Null

dotnet user-secrets set "Telegram:BotToken" "<BOT-TOKEN>" --project ".\sy_api\API\API.csproj"
dotnet user-secrets set "Telegram:AllowedUserId" "<NUMERIC-SENDER-ID>" --project ".\sy_api\API\API.csproj"
dotnet user-secrets set "Telegram:WebhookSecretToken" "<RANDOM-LONG-SECRET>" --project ".\sy_api\API\API.csproj"
dotnet user-secrets set "Telegram:PhotoStoragePath" "$photoStoragePath" --project ".\sy_api\API\API.csproj"
dotnet user-secrets set "ConnectionStrings:SyDatabase" "Data Source=$databasePath" --project ".\sy_api\API\API.csproj"

dotnet user-secrets list --project ".\sy_api\API\API.csproj"
```

Do not send the `dotnet user-secrets list` output to anyone. It contains secrets.

Start the API:

```powershell
dotnet run --project ".\sy_api\API\API.csproj" --launch-profile http
```

Expected API address: `http://localhost:5033`.

In another terminal, start the frontend:

```powershell
Set-Location ".\sy_website"
npm run dev
```

The usual    address is `http://localhost:5173`. Set `VITE_API_URL=http://localhost:5033` in `.env.local` if needed.

---

## 4. Expose the API through ngrok

### Docker

```powershell
ngrok http 8080
```

### Local API

```powershell
ngrok http 5033
```

Copy the HTTPS forwarding URL, for example `https://1234-abcd.ngrok-free.app`. Keep ngrok running for the whole test.

Verify it reaches the API:

```powershell
$publicBaseUrl = "<NGROK-HTTPS-URL>"
$ngrokHeaders = @{ "ngrok-skip-browser-warning" = "true" }
Invoke-RestMethod -Uri "$publicBaseUrl/healthz" -Headers $ngrokHeaders
Invoke-RestMethod -Uri "$publicBaseUrl/api/albums" -Headers $ngrokHeaders
```

The `ngrok-skip-browser-warning` header bypasses the free-tier interstitial for these PowerShell checks. `ERR_NGROK_6024` is ngrok's browser warning page; it does not by itself mean the API is down.

Expected responses are `{"status":"healthy"}` and `[]`. If these requests still fail, verify the local tunnel target: use `ngrok http 8080` for Docker Compose or `ngrok http 5033` for the local API, and make sure that service is running.

---

## 5. Register the Telegram webhook

Use the same bot token and webhook secret used by the running API.

```powershell
$botToken = "<BOT-TOKEN>"
$webhookSecret = "<RANDOM-LONG-SECRET>"
$publicBaseUrl = "<NGROK-HTTPS-URL>"
$webhookUrl = "$publicBaseUrl/api/telegram/webhook"

$body = @{
  url = $webhookUrl
  secret_token = $webhookSecret
}

Invoke-RestMethod `
  -Method Post `
  -Uri "https://api.telegram.org/bot$botToken/setWebhook" `
  -Body $body

Invoke-RestMethod `
  -Uri "https://api.telegram.org/bot$botToken/getWebhookInfo"
```

The `getWebhookInfo` result should show:

- `url` equals the webhook URL.
- `pending_update_count` is usually `0`.
- `has_custom_certificate` is false.
- No old error is present.

To remove the webhook at the end:

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "https://api.telegram.org/bot$botToken/setWebhook" `
  -Body @{ url = "" }
```

---

## 6. Test missing and wrong webhook secrets

These HTTP checks confirm Telegram cannot bypass the secret header.

### Missing header

```powershell
$baseUrl = "<NGROK-HTTPS-URL>"
curl.exe --silent --output NUL --write-out "%{http_code}" `
  --request POST `
  --header "Content-Type: application/json" `
  --data '{"update_id":1,"message":{"message_id":1,"text":"test"}}' `
  "$baseUrl/api/telegram/webhook"
```

Expected status: `401`.

### Wrong header

```powershell
curl.exe --silent --output NUL --write-out "%{http_code}" `
  --request POST `
  --header "Content-Type: application/json" `
  --header "X-Telegram-Bot-Api-Secret-Token: wrong-secret" `
  --data '{"update_id":1,"message":{"message_id":1,"text":"test"}}' `
  "$baseUrl/api/telegram/webhook"
```

Expected status: `401`.

### Correct header

```powershell
$correctSecret = "<RANDOM-LONG-SECRET>"
curl.exe --silent --output NUL --write-out "%{http_code}" `
  --request POST `
  --header "Content-Type: application/json" `
  --header "X-Telegram-Bot-Api-Secret-Token: $correctSecret" `
  --data '{"update_id":1,"message":{"message_id":1,"text":"test"}}' `
  "$baseUrl/api/telegram/webhook"
```

Expected status: `200`. The message has no known Telegram user ID, so the service should ignore it silently.

---

## 7. Select a test album

In your Telegram bot chat, send:

```text
/shoot manual-test
```

Expected bot reply:

```text
📷 Album set to: manual-test
```

This proves the `/shoot` command reached Telegram, passed the whitelist, and was stored in the database.

On a follow-up test, try mixed-case:

```text
/shoot Manual-Test
```

It should reuse the same album rather than create a new one, because album names are compared case-insensitively.

---

## 8. Upload a regular Telegram photo

In Telegram:

1. Send a normal photo to the bot, not as a file/document.
2. Wait for `📸 Photo saved.`.

Because the API processes and stores display and thumbnail variants, it will keep only JPEG files.

### Verify files

#### Docker

Copy the photo folder from the container:

```powershell
New-Item -ItemType Directory -Path ".\manual-test-output" -Force | Out-Null
docker compose cp api:/app/data/photos/manual-test/. ".\manual-test-output"
Get-ChildItem ".\manual-test-output"
```

Or copy the individual volume files to inspect them. For a live folder, use:

```powershell
docker compose exec api sh -lc "find /app/data/photos/manual-test -maxdepth 1 -type f -printf '%f %s bytes\n'"
```

#### Local API

```powershell
$photoFolder = Join-Path $env:LOCALAPPDATA "SyPortfolio\photos\manual-test"
explorer $photoFolder
Get-ChildItem $photoFolder
```

Expected for one photo:

- One `{32hex}.jpg` display file.
- One `{32hex}_thumb.jpg` thumbnail file.
- The original Telegram bytes are not stored.
- Display dimensions are at most `2048 x 2048` on the longest side.
- Thumbnail dimensions are at most `600 x 600` on the longest side.

The exact API database row and display dimensions are more reliable than examining files manually.

---

## 9. Inspect the SQLite database

### Recommended SQL tool

Open either a copied Docker database or the local database in DB Browser for SQLite.

#### Copy the Docker database

```powershell
docker compose cp api:/app/data/sy.db ".\sy-manual-test.db"
```

Open `sy-manual-test.db` in DB Browser for SQLite.

#### Local database

Open:

```text
%LOCALAPPDATA%\SyPortfolio\sy.db
```

If it was not configured, it may be in:

```text
sy_api\API\bin\Debug\net10.0\sy.db
```

### SQL queries

```sql
SELECT Id, Name, NormalizedName, CreatedAt
FROM Photoshoots
ORDER BY Id DESC;
```

Expected `manual-test` in `Photoshoots`.

```sql
SELECT
  Id,
  PhotoshootId,
  StorageKey,
  ThumbnailKey,
  OriginalFileName,
  ContentType,
  SizeBytes,
  Width,
  Height,
  UploadedAt,
  TelegramFileUniqueId
FROM Photos
ORDER BY Id DESC;
```

Expected:

- `PhotoshootId` matches the `manual-test` album row.
- `StorageKey` starts with `manual-test/` and ends in `.jpg`.
- `ThumbnailKey` starts with `manual-test/` and ends in `_thumb.jpg`.
- `ContentType` is `image/jpeg`.
- `Width` and `Height` contain processed display dimensions.
- `TelegramFileUniqueId` is populated.
- `OriginalFileName` is null for a regular Telegram photo.

```sql
SELECT ChatId, PhotoshootId, UpdatedAt
FROM ChatAlbums;
```

Expected the test chat ID maps to the `manual-test` album.

---

## 10. Verify the public API

### Docker

```powershell
$baseUrl = "http://localhost:8080"
```

### Local API

```powershell
$baseUrl = "http://localhost:5033"
```

List albums:

```powershell
$albums = Invoke-RestMethod "$baseUrl/api/albums"
$albums | ConvertTo-Json -Depth 5
```

The `manual-test` album should appear with `name: "manual-test"`. The response contains the ID, public album name, creation date, photo count and cover URL.

Open the album photos endpoint:

```powershell
$albumId = $albums[0].id
$photos = Invoke-RestMethod "$baseUrl/api/albums/$albumId/photos"
$photos | ConvertTo-Json -Depth 5
```

Verify each photo has:

- `id`
- `url`
- `thumbnailUrl`
- `width`
- `height`
- `uploadedAt`

Open the images in a browser or download them:

```powershell
$photo = $photos[0]

Start-Process "$baseUrl$($photo.thumbnailUrl)"
Start-Process "$baseUrl$($photo.url)"
```

Verify:

- The display URL opens an image.
- The thumbnail URL opens a smaller image.
- The browser's response headers include one-year immutable cache.
- `/api/albums/999999/photos` returns `404`.
- `/api/photos/999999/content` returns `404`.

---

## 11. Verify the website

### Docker

Open `http://localhost:8080`.

### Local development

Open `http://localhost:5173`, or the Vite address shown in the terminal.

Check:

- The home page shows the Albums section.
- `manual-test` appears as `Álbum <id>`.
- The cover is a thumbnail.
- The photo count is correct.
- `/albums` shows the album.
- `/albums/<id>` shows the photo grid.
- Clicking a photo opens zoom with the display image.
- The WhatsApp call to action is visible.
- The album page title is `Álbum <id> — Syella Pinheiro`.

If the album is missing:

1. Verify `VITE_API_URL` points to the API.
2. Check browser developer tools for `/api/albums` failures.
3. Verify the album is public: it must not be `default` and must contain at least one photo.

---

## 12. Test restart persistence

### Docker

```powershell
docker compose restart api
docker compose ps
docker compose logs --tail=40 api
```

Wait for the API to become healthy.

### Local API

Press `Ctrl+C` in the API terminal, then start it again:

```powershell
dotnet run --no-build --project ".\sy_api\API\API.csproj" --launch-profile http
```

Send this in Telegram:

```text
/shoot manual-test
```

Then send another regular photo.

It should:

- Reuse the existing album row.
- Keep the same album ID.
- Add a second photo row.
- Persist the active chat-to-album mapping.
- Put the file under `manual-test/`.

Verify in SQLite that `Photoshoots` still has only one `manual-test` row and `Photos` has both uploads.

Also test a selection made before the restart but without repeating `/shoot`:

1. Select `manual-test`.
2. Restart.
3. Send a photo without `/shoot` again.

Expected: the photo still lands in `manual-test` because active album state is stored in `ChatAlbum`.

---

## 13. Test image documents

In Telegram, send images using **Send as File / Send as Document**.

### PNG document

Choose a PNG and send it as a document.

Expected reply:

```text
✅ Photo uploaded successfully.
```

Expected:

- Storage key ends in `.jpg`, not `.png`.
- `ThumbnailKey` ends in `_thumb.jpg`.
- Database `ContentType` is `image/jpeg`.
- The original PNG file is not stored.
- `OriginalFileName` contains the original document filename.

### WEBP document

Choose a valid WEBP image and send it as a document.

Expected:

- The same processing and success behavior as PNG.
- Both stored files are JPEG.

### PDF or text document

Send a PDF or text document.

Expected reply:

```text
⚠️ Only JPG, PNG or WEBP images are accepted.
```

Expected:

- No row is added.
- No file is created.
- No Telegram download call is made.

---

## 14. Test Telegram sender authorization

This test requires a second Telegram account or an account with a different `from.id`.

Send `/shoot unauthorized-test` and a photo from the second account.

Expected:

- Webhook returns `200` to Telegram.
- The bot sends no reply.
- No album is created.
- No photo row is added.
- No file is created.

The API will log a warning containing the unauthorized sender ID.

---

## 15. Test document size rejection

The API rejects documents whose Telegram `file_size` is greater than `20 * 1024 * 1024` bytes.

If a Telegram client allows a test file larger than 20 MB, send it as a document.

Expected reply:

```text
⚠️ File too large for the bot (max 20 MB). Please export a smaller version.
```

Expected:

- No `getFile` call.
- No database row.
- No display or thumbnail file.

---

## 16. Test metadata and processing

For a reliable test, use a phone portrait or image with EXIF orientation and GPS metadata.

Check in the API album JSON:

- Large images are resized to a longest side of 2048 or less.
- Thumbnails are resized to a longest side of 600 or less.
- A phone portrait is oriented correctly.
- The original is not present in the album folder.

To inspect GPS removal, use a metadata tool such as ExifTool:

```powershell
exiftool "<DISPLAY-FILE>"
exiftool "<THUMBNAIL-FILE>"
```

Expected:

- No GPS fields.
- No EXIF author/camera personal fields.
- No IPTC/XMP data.

An ICC profile may remain, as it is intentionally preserved for colour accuracy.

---

## 17. Test duplicate delivery behavior

Telegram retries updates that appear to fail or time out. To force a real repeat delivery:

1. Temporarily stop the API after Telegram sends an update.
2. Telegram should retry or redeliver the update.
3. Restart the API.

Alternatively, resend the same photo and Telegram creates a new `file_unique_id` for the new delivery, so that is not a duplicate test.

Do not use two Telegram messages with the same photo as the same redelivery: each real message normally has a different `update_id`, but the API keys duplicate protection by `TelegramFileUniqueId`.

Verify after a retry in SQLite:

- Exactly one `Photo` row for that `TelegramFileUniqueId`.
- Exactly one display file.
- Exactly one thumbnail file.
- The bot still receives a success reply.

---

## 18. Test public visibility

The following albums are intentionally not public:

- `default`, unless it contains no special public behavior.
- An empty album.

Verify:

```powershell
$baseUrl = "<LOCAL-OR-DOCKER-BASE-URL>"
Invoke-RestMethod "$baseUrl/api/albums"
```

The public list must:

- Exclude `default`.
- Exclude albums with zero photos.
- Display the name supplied after `/shoot` as the public album title; never expose storage keys.
- Be ordered newest first.

---

## 19. Docker persistence check

With Docker Compose:

1. Upload a photo.
2. Copy the database or query it in the container.
3. Run:

```powershell
docker compose down
docker compose up -d
docker compose ps
```

4. Open `http://localhost:8080/albums`.

Expected:

- The album remains in the website.
- The photo remains accessible.
- Database and files survive because they use the `sy-data` named volume.

`docker compose down -v` would delete the persistent volume. Do not use `-v` while preserving test data.

---

## 20. Final cleanup

Remove the Telegram webhook:

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "https://api.telegram.org/bot$botToken/setWebhook" `
  -Body @{ url = "" }
```

Stop ngrok with `Ctrl+C`.

Stop local API/frontend with `Ctrl+C`.

Stop Docker:

```powershell
docker compose down
```

Keep the Docker volume if you want to preserve the database and photos for the next test. Delete it only with:

```powershell
docker compose down -v
```

Do not keep real Telegram credentials in `.env`, markdown files, screenshots or terminal transcripts.

---

## 21. Pass/fail result sheet

Record the result for each item:

| Check | Result | Evidence |
|---|---|---|
| API/website reachable | PASS/FAIL | URL |
| ngrok HTTPS reachable | PASS/FAIL | ngrok URL |
| Missing webhook secret returns 401 | PASS/FAIL | HTTP status |
| Wrong webhook secret returns 401 | PASS/FAIL | HTTP status |
| Correct webhook secret returns 200 | PASS/FAIL | HTTP status |
| `/shoot` reply received | PASS/FAIL | Telegram reply |
| Regular photo reply received | PASS/FAIL | Telegram reply |
| Display and thumbnail files exist | PASS/FAIL | Folder listing |
| Album row exists in SQLite | PASS/FAIL | SQL result |
| Photo row exists in SQLite | PASS/FAIL | SQL result |
| Active album mapping exists | PASS/FAIL | SQL result |
| Restart retains active album | PASS/FAIL | Photo location |
| Public album API works | PASS/FAIL | JSON |
| Photo API works | PASS/FAIL | Browser/image response |
| Album appears on website | PASS/FAIL | Browser screenshot |
| Album/zoom page works | PASS/FAIL | Browser screenshot |
| PNG document works | PASS/FAIL | Telegram reply |
| Unsupported PDF rejected | PASS/FAIL | Telegram reply |
| Unauthorized sender ignored | PASS/FAIL | No reply/file/row |
| Docker restart preserves data | PASS/FAIL | Album and photo still visible |
