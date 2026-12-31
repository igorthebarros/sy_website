# sy_website

Portfolio website for women and family photography. The active portfolio is
managed through Telegram photo uploads and public album APIs. Instagram Graph
API endpoints remain in the backend, but the Instagram gallery is not rendered
on the website and does not supply its portfolio albums.

See [Project Documentation](PROJECT_DOCUMENTATION.md) for the current
architecture, routes, analytics, and styling, or the
[frontend README](sy_website/README.md) for Vite development commands.
Consent-based GA4 tracking is implemented, but measurement IDs and live
pre-production/production validation remain pending; see the
[WhatsApp conversion plan](markdowns/photographer-whatsapp-conversion-plan.md).

## Wave 0 Security Baseline

Before running the API, rotate previously exposed tokens and configure secrets locally.

### 1) Rotate compromised credentials

- Revoke and recreate Telegram bot token using BotFather.
- Regenerate Instagram access token in Meta developer tools.

### 2) Configure API secrets with user-secrets (development)

Run these commands from `sy_api/API`:

Telegram settings are required for the upload workflow. The Instagram settings
are optional and are only used by the retained backend Instagram endpoints;
they are not needed to display portfolio albums.

```powershell
# Optional: only for the retained Instagram backend endpoints.
dotnet user-secrets set "Instagram:AccountId" "<your-instagram-account-id>"
dotnet user-secrets set "Instagram:Token" "<your-instagram-access-token>"

dotnet user-secrets set "Telegram:BotToken" "<your-telegram-bot-token>"
dotnet user-secrets set "Telegram:AllowedUserId" "<your-telegram-user-id>"
```

### 3) Verify no secrets are tracked

The repository `appsettings.json` now keeps secret keys with empty values.
Do not commit live credentials to source control.

### Local Telegram photo folder (Windows)

Run this block from the **repository root** to keep uploaded photos outside the API build output:

```powershell
$photoStoragePath = Join-Path $env:LOCALAPPDATA "SyPortfolio\photos"
New-Item -ItemType Directory -Path $photoStoragePath -Force | Out-Null
dotnet user-secrets set "Telegram:PhotoStoragePath" "$photoStoragePath" --project ".\sy_api\API\API.csproj"
Write-Host "Photo folder: $photoStoragePath"
```

The base folder is `%LOCALAPPDATA%\SyPortfolio\photos`; an album selected with `/shoot test` is saved under its `test` subfolder. This User Secrets setting applies locally in Development and is not distributed through Git.

For a public album, select it with `/shoot <album>`, then set its search-friendly description with `/description <text>` (up to 1000 characters); use `/description clear` to remove it. A caption sent with a photo is also published with that photo (up to 1024 characters). These are public fields—write accurate descriptions and don't include sensitive personal details or private locations.

After changing the setting, stop the API with `Ctrl+C` and restart it from the repository root:

```powershell
dotnet run --no-build --project ".\sy_api\API\API.csproj" --launch-profile http
```

Use `--no-build` only when the API has already been built and no source code has changed. Keep ngrok running. The active album is stored in the database, so it survives the restart: send one regular photo (or `/shoot test` first if you never selected an album). After `Photo saved.`, check the file:

```powershell
explorer (Join-Path $env:LOCALAPPDATA "SyPortfolio\photos\test")
```

If `Telegram:PhotoStoragePath` is empty or unset, storage falls back to `AppContext.BaseDirectory/photo-storage` (typically `sy_api\API\bin\Debug\net10.0\photo-storage` during local Debug runs). Changing the setting does not move existing uploads.

### Local album database (Windows)

Albums and photos are recorded in a SQLite database. The API creates it and applies migrations on startup. To keep it next to the photos instead of the build output, run from the **repository root**:

```powershell
dotnet user-secrets set "ConnectionStrings:SyDatabase" "Data Source=$env:LOCALAPPDATA\SyPortfolio\sy.db" --project ".\sy_api\API\API.csproj"
```

If `ConnectionStrings:SyDatabase` is empty or unset, the database is `AppContext.BaseDirectory/sy.db` (typically `sy_api\API\bin\Debug\net10.0\sy.db`).

### Building on a machine with a private NuGet feed

If `dotnet build` fails with `NU1301` because a private feed is configured globally, restore from nuget.org only and build without restoring:

```powershell
dotnet restore sy_api/sy_api.slnx --source https://api.nuget.org/v3/index.json
```

```powershell
dotnet build sy_api/sy_api.slnx --no-restore
```

See [Telegram Bot Integration](PROJECT_DOCUMENTATION.md#telegram-bot-integration) for configuration details and [the testing checklist](markdowns/testing-checklist.md#manual-local-integration-validation--2026-10-08) for the verified local test.

## Test the current project

For the complete manual Telegram, SQLite, image and website integration procedure, see [Manual End-to-End Testing Guide](markdowns/manual-end-to-end-testing.md).

On Windows, run the complete local validation from the repository root:

```powershell
.\scripts\Test-Project.ps1
```

The script restores and builds the backend, runs all backend and frontend tests, builds the frontend, starts Docker Compose, and checks the website, health endpoint, album API, SPA route fallback, and Telegram secret rejection. It stops the Compose stack after the test unless `-KeepContainersRunning` is provided.

To skip container checks in environments without Docker:

```powershell
.\scripts\Test-Project.ps1 -SkipDocker
```
