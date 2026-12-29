# Syella Pinheiro — Frontend

React, TypeScript, and Vite application for the photographer's portfolio. The home loads public albums from the .NET API; the Instagram gallery component remains in source but is not rendered.

For repository-wide setup, Telegram credentials, SQLite storage, Docker Compose, and the end-to-end test script, see the [root README](../README.md) and [project documentation](../PROJECT_DOCUMENTATION.md).

## Requirements

- Node.js 24 (the frontend Docker build uses `node:24-alpine`).
- The API running locally or through Docker Compose to load album data.

## Local development

```powershell
npm ci
$env:VITE_API_URL = "http://localhost:5033"
npm run dev
```

Vite normally serves the app at `http://localhost:5173`. `VITE_API_URL` is optional when the web server proxies API requests; when running the API directly at its HTTP launch-profile address, set it to `http://localhost:5033`.

## Available commands

```powershell
npm test
npm run lint
npx tsc --noEmit -p tsconfig.app.json
npm run build
npm run preview
```

## Routes and data

- `/` — Hero, recent albums, About.
- `/albums` — all public albums.
- `/albums/:id` — album photos and WhatsApp contact CTA.
- `/privacy` — draft privacy and cookies policy.

The frontend uses `VITE_API_URL` as the API base URL. Without it, API paths are relative and can be handled by the Nginx proxy used by Docker Compose.

## Analytics

GA4 is consent-based. `VITE_GA_MEASUREMENT_ID` and `VITE_GA_DEBUG` are build-time variables; the tag and consent banner are not enabled when the Measurement ID is empty. Do not put secrets in `VITE_*` variables. See the [WhatsApp conversion and GA4 rollout plan](../markdowns/photographer-whatsapp-conversion-plan.md) for setup and validation requirements.

## Related source

- `src/pages/HomePage.tsx` — home content and album loading.
- `src/services/AlbumService.ts` — public album API calls.
- `src/analytics/` — consent storage and GA4 tracking.
- `src/pages/PrivacyPolicy.tsx` — draft policy copy.
