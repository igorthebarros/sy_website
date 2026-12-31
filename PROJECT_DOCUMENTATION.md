# SY Photography — Project Documentation

> **Updated:** 2026-12-29
> This document describes the implementation on `main`. For setup and secrets, see [README.md](./README.md). For hands-on Telegram testing, see [the manual end-to-end guide](./markdowns/manual-end-to-end-testing.md).

## Product overview

The site is a public photography portfolio for women in every phase of life and family photography. The photographer uploads photos through a Telegram bot; the API stores processed image variants and exposes public albums for the React site. Visitors can browse albums and contact the photographer through WhatsApp.

The Instagram Graph API integration remains in the backend, but the Instagram gallery is not rendered by the website and is not the portfolio's content source. `Gallery.tsx` and its service remain in the repository as unused legacy frontend code.

## Current stack

| Area | Technology |
|---|---|
| Frontend | React 19, TypeScript 5.9, Vite 7, React Router 7 |
| Frontend UI | Framer Motion, React Photo View, React Icons |
| Frontend tests | Vitest 4, React Testing Library, jsdom |
| Backend | ASP.NET Core / .NET 10 |
| Persistence | SQLite, EF Core 10 |
| Photo processing | SkiaSharp 3.119.4 |
| Hosting | Docker Compose; Nginx serves the Vite build and proxies API traffic |

Package versions are maintained in `sy_website/package.json` and the backend project files; consult those manifests rather than copying version numbers from old design plans.

## Architecture and current behavior

```text
Photographer ──Telegram──> Telegram Bot API
                               │ webhook
                               ▼
                         ASP.NET Core API
                         ├─ SQLite album/photo metadata
                         ├─ local photo storage
                         └─ processed display + thumbnail JPEGs
                               │ /api/albums and /api/photos
                               ▼
                         React + Vite portfolio
                         Hero → Albums → About
                         WhatsApp contact CTAs
```

### Website routes

| Route | Behavior |
|---|---|
| `/` | Hero, recent albums, then About. The recent-albums section is hidden when no public albums are available. |
| `/albums` | Lists all public albums. |
| `/albums/:id` | Displays an album's thumbnails, opens display-size photos in a lightbox, and provides a WhatsApp CTA. |
| `/privacy` | Draft privacy and cookies policy. Legal and operational details still need confirmation before public analytics activation. |
| Other paths | Redirect to `/`. |

The current home order is **Hero → Albums → About**. This records the runtime order in `HomePage.tsx`; it differs from an earlier design decision documented in the Wave 4 materials.

### Public API

| Method and route | Purpose |
|---|---|
| `POST /api/telegram/webhook` | Receives authorized Telegram updates and photo uploads. |
| `GET /api/albums` | Lists public albums, newest first, with `name`, `createdAt`, `photoCount`, and `coverPhotoUrl`. The `default` album and albums without photos are hidden. |
| `GET /api/albums/{id}/photos` | Lists photos with display and thumbnail URLs, dimensions, and upload time. |
| `GET /api/photos/{id}/content` | Serves the display image. |
| `GET /api/photos/{id}/thumbnail` | Serves the thumbnail, with fallback for legacy rows. |
| `GET /healthz` | Health check used by Docker Compose. |

Album names entered with `/shoot` are public titles. Photo URLs use IDs, not storage paths. Uploaded images are processed into display images (maximum 2048 px) and thumbnails (maximum 600 px); originals are not retained, and personal image metadata is removed.
`coverPhotoUrl` currently serves the display image; the Wave 4 design proposed using a thumbnail for album covers.

There is no album/photo deletion command or admin UI. Photo removal is a manual database-and-file operation: remove the photo row and both stored variants together; deleting only the files leaves a broken public listing.

### Retained Instagram backend

The backend still has Instagram account/profile and media-read routes, including `GET /instagram/posts`, and needs Instagram credentials for those routes. The React home does not mount the Instagram `Gallery` component or call the Instagram service. The Instagram POST publishing/comment routes are placeholders, not working publishing features. Do not describe Instagram as the source of the site's current gallery.

## Branding and content

- Hero headline: **“O agora, para sempre.”**
- The portfolio focuses on portraits of women and family memories; the About section has current Portuguese copy and a photographer portrait.
- Theme colors: ivory `#F7F2EA`, rose sand `#E6D7CC`, berry `#61243D`, dark coffee `#292124`, and clay `#B57560`.
- Site metadata identifies Curitiba, Paraná. The photographer's service area beyond Curitiba remains an open question.
- A favicon and social-share `og:image` remain pending; see [open questions](./markdowns/open-questions-photographer.md).

## Analytics and privacy

GA4 tracking is implemented on `main`, but collection is disabled unless a valid `VITE_GA_MEASUREMENT_ID` is supplied at build time and the visitor accepts analytics. The consent preference is versioned, synchronized between tabs, and can be revoked. The implementation sends manual page views and WhatsApp CTA clicks; a click is not treated as a confirmed conversation or lead.

The `/privacy` page is a draft. The responsible entity, retention settings, international transfer details, and the independent Google Fonts request still need review. No claim of legal compliance or live GA4 validation is made here. See the [WhatsApp conversion and GA4 rollout plan](./markdowns/photographer-whatsapp-conversion-plan.md) for property setup and validation steps.

## Configuration

### Local frontend and API

From the repository root, follow the [root README](./README.md) for API secrets, SQLite/photo storage, and Telegram setup. Common commands:

```powershell
Set-Location ".\sy_website"
npm ci
npm run dev
```

The Vite development server normally runs at `http://localhost:5173`. The API's HTTP launch profile runs at `http://localhost:5033`. Set `VITE_API_URL=http://localhost:5033` in the frontend's local environment when running the API outside Docker.

### Docker Compose

From the repository root:

```powershell
docker compose up -d --build
docker compose ps
```

The web container is exposed at `http://localhost:8080` by default; the API is internal to the Compose network and is reached through the web proxy. Compose persists the SQLite database and uploaded photos in the `sy-data` volume.

Relevant local `.env` values:

| Variable | Purpose |
|---|---|
| `TELEGRAM_BOT_TOKEN` | Telegram bot credential. |
| `TELEGRAM_ALLOWED_USER_ID` | Telegram sender allowed to control the bot. |
| `TELEGRAM_WEBHOOK_SECRET_TOKEN` | Secret used to authenticate webhook requests. |
| `INSTAGRAM_ACCOUNT_ID`, `INSTAGRAM_TOKEN` | Only for the retained Instagram backend routes; not needed to display portfolio albums. |
| `PUBLIC_WEB_ORIGIN` | Public website origin used for API CORS and absolute URLs in `robots.txt` and `sitemap.xml`. |
| `WEB_PORT` | Host port for the web container; defaults to `8080`. |
| `VITE_GA_MEASUREMENT_ID`, `VITE_GA_DEBUG` | Frontend build-time GA4 settings. Use separate test and production IDs; leave the ID empty to disable the tag and consent banner. |

Values prefixed `VITE_` are embedded in the frontend bundle at build time; changing them requires rebuilding the web image. Never put secrets in `VITE_*` variables.

## Testing

Run from the repository root:

```powershell
.\scripts\Test-Project.ps1
```

Frontend commands, from `sy_website`:

```powershell
npm test
npm run lint
npx tsc --noEmit -p tsconfig.app.json
npm run build
```

Backend commands:

```powershell
dotnet build sy_api/sy_api.slnx
dotnet test sy_api/Tests/Tests.csproj
```

The script also supports `-SkipDocker` where a Docker daemon is unavailable. See the [testing checklist](./markdowns/testing-checklist.md) for dated execution records and the [manual end-to-end guide](./markdowns/manual-end-to-end-testing.md) for real Telegram verification.

## Current open items

- Confirm the photographer's service area beyond Curitiba.
- Photo and album removal remains manual; there is no self-service delete workflow.
- Choose a real social-sharing image and provide the production domain for `og:image`.
- Obtain and confirm the logo/favicon.
- Complete review of the draft privacy policy and GA4 property settings; validate on a public pre-production environment before production collection.
- Keep Instagram backend routes only if they remain an intended capability; the current portfolio does not depend on them.
