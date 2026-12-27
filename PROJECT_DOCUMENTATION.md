# Syella Pinheiro Photography Portfolio - Project Documentation

## Table of Contents
1. [Executive Summary](#executive-summary)
2. [Tech Stack](#tech-stack)
3. [Architecture & Design Patterns](#architecture--design-patterns)
4. [Project Structure](#project-structure)
5. [Frontend Components](#frontend-components)
6. [Backend Services](#backend-services)
7. [Data Models](#data-models)
8. [Styling & Design System](#styling--design-system)
9. [Development Setup & Workflow](#development-setup--workflow)
10. [API Reference](#api-reference)
11. [Deployment & Hosting](#deployment--hosting)
12. [Telegram Bot Integration](#telegram-bot-integration)
13. [Contributing Guidelines](#contributing-guidelines)
14. [Future Roadmap](#future-roadmap)

---

## Executive Summary

**Project Name:** Syella Pinheiro Photography Portfolio Website

**Description:** A modern, full-stack photographer portfolio website designed to showcase professional photography services integrated with Meta's Instagram Graph API and Telegram Bot automation for photoshoot management.

**Primary User:** Syella Pinheiro - Professional Photographer

**Key Features:**
- Dynamic Instagram photo gallery powered by real Instagram posts
- Modern, animated user interface with smooth transitions
- Responsive design optimized for all devices
- RESTful API backend with Swagger documentation
- Telegram Bot integration for automated photoshoot uploads
- Professional portfolio sections (About, Services, Gallery, Contact)

**Core Purpose:** Establish a professional online presence with automated content management, enabling photographers to showcase their work dynamically while streamlining photoshoot documentation and sharing through Telegram Bot integration.

---

## Tech Stack

### Frontend
| Technology | Version | Purpose |
|-----------|---------|---------|
| **React** | 19.2.0 | UI framework and component architecture |
| **TypeScript** | 5.9.3 | Type-safe JavaScript development |
| **Vite** | 7.3.1 | Build tool and development server |
| **Framer Motion** | 12.34.3 | Advanced animations and motion effects |
| **React Photo View** | 1.2.7 | Image gallery and lightbox functionality |
| **React Icons** | 5.5.0 | Icon library (FontAwesome 6) |
| **React Router DOM** | 7.13.0 | Client-side routing (prepared for future use) |

### Backend
| Technology | Version | Purpose |
|-----------|---------|---------|
| **.NET** | 10.0 | Web framework and runtime |
| **ASP.NET Core** | 10.0 | Web API framework |
| **C#** | Latest | Backend language |
| **Swashbuckle** | 10.1.4 | OpenAPI/Swagger documentation |

### Infrastructure & Deployment
| Technology | Purpose |
|-----------|---------|
| **Docker** | Containerization for development and deployment |
| **Node.js** | 24 Alpine - Runtime for frontend containerization |
| **.NET Runtime** | Backend execution environment |

### Development Tools
| Tool | Purpose |
|------|---------|
| **ESLint** | Code quality and consistency |
| **npm** | Frontend package management |
| **.NET CLI** | Backend package and project management |
| **Git** | Version control |

---

## Architecture & Design Patterns

### Overall Architecture
This project follows a **modern monorepo architecture** with clear separation between frontend and backend concerns.

```
┌─────────────────────────────────────────────────────────┐
│                    CLIENT BROWSER                       │
└────────────┬────────────────────────────────────────────┘
             │
┌────────────▼────────────────────────────────────────────┐
│         REACT FRONTEND (Port 3420)                      │
│  ├─ Components (Navbar, Hero, About, Gallery, Footer)  │
│  ├─ Services (InstagramService API calls)              │
│  ├─ Models (TypeScript type definitions)               │
│  └─ Styles (CSS Modules, Global Styles)                │
└────────────┬────────────────────────────────────────────┘
             │
             │ HTTP REST API
             │ (CORS Enabled)
             │
┌────────────▼────────────────────────────────────────────┐
│        .NET 10.0 BACKEND API                            │
│  ├─ InstagramController (API endpoints)                │
│  ├─ InstagramService (Business logic)                  │
│  ├─ InstagramClient (Meta API integration)             │
│  └─ Swagger/OpenAPI Documentation                      │
└─────────────────────────────────────────────────────────┘
             │
             │ HTTP Requests
             │
┌────────────▼────────────────────────────────────────────┐
│    META INSTAGRAM GRAPH API                             │
│    (Real Instagram posts & media)                       │
└─────────────────────────────────────────────────────────┘
```

### Design Patterns Used

#### 1. Component-Based Architecture (Frontend)
- **Pattern:** React functional components with hooks
- **Benefits:** Reusable, modular, easy to test and maintain
- **Examples:** Navbar, Hero, About, Gallery, Footer components

#### 2. Service Layer Pattern
- **Pattern:** API calls abstracted into service classes
- **Benefits:** Separation of concerns, easier testing, centralized API logic
- **Implementation:** `InstagramService.tsx` handles all Instagram API communication
- **Location:** `src/services/InstagramService.tsx`

#### 3. Clean Architecture (Backend)
- **Pattern:** Three-layer architecture (API → Service → Infrastructure)
- **Benefits:** Maintainability, testability, clear dependency flow
- **Layers:**
  - **API Layer:** Controllers and HTTP endpoints (`InstagramAPI`)
  - **Service Layer:** Business logic (`InstagramService`)
  - **Infrastructure Layer:** External API integration (`InstagramInfrastructure`)

#### 4. REST API with OpenAPI Documentation
- **Pattern:** Standard REST conventions with Swagger/OpenAPI
- **Benefits:** Consistent API design, self-documenting, easier integration
- **Tools:** Swashbuckle generates OpenAPI specs automatically
- **Access:** Swagger UI available at `/swagger` in development

#### 5. Dependency Injection
- **Frontend:** Service functions imported where needed
- **Backend:** .NET DI container manages service lifetimes
- **Benefits:** Loose coupling, testability, configuration management

#### 6. CSS Modules with Global Styles
- **Pattern:** Co-located component styles with global theme variables
- **Benefits:** Style isolation, maintainability, consistent theming
- **Structure:** Each component has associated `.css` file + global `global.css`

### Architectural Decisions & Rationale

| Decision | Rationale |
|----------|-----------|
| **Monorepo Structure** | Easier to manage related frontend/backend, shared documentation, unified version control |
| **React + TypeScript** | Type safety, large ecosystem, component reusability, excellent developer experience |
| **Vite over Create React App** | Faster development, better build performance, modern tooling |
| **.NET Backend** | Strong typing, performance, enterprise-grade frameworks, excellent API tooling |
| **Instagram Graph API** | Real-time portfolio updates, no manual content management, SEO benefits |
| **Docker Containerization** | Consistent development/production environments, easy deployment, scalability |
| **Framer Motion** | Professional animations, performance optimized, easy API for complex effects |

---

## Project Structure

### Root Directory
```
sy_website/
├── sy_website/                 # Frontend (React + TypeScript + Vite)
├── sy_api/                     # Backend (.NET 10.0)
├── README.md                   # Project overview and Telegram Bot info
└── PROJECT_DOCUMENTATION.md    # This file
```

### Frontend Structure: `/sy_website`
```
sy_website/
├── src/
│   ├── main.tsx                # React entry point
│   ├── App.tsx                 # Root component with page layout
│   ├── index.html              # HTML shell
│   │
│   ├── components/             # Feature-based components
│   │   ├── navbar/
│   │   │   ├── Navbar.tsx      # Navigation bar component
│   │   │   └── Navbar.css      # Navbar styles
│   │   ├── hero/
│   │   │   ├── Hero.tsx        # Hero/banner section
│   │   │   └── Hero.css        # Hero styles
│   │   ├── about/
│   │   │   ├── About.tsx       # About section with bio
│   │   │   └── About.css       # About styles
│   │   ├── gallery/
│   │   │   ├── Gallery.tsx     # Instagram photo gallery
│   │   │   └── Gallery.css     # Gallery styles
│   │   └── footer/
│   │       ├── Footer.tsx      # Footer with social links
│   │       └── Footer.css      # Footer styles
│   │
│   ├── services/
│   │   └── InstagramService.tsx  # API service for Instagram data
│   │
│   ├── models/
│   │   └── InstagramPost.tsx   # TypeScript types and interfaces
│   │
│   ├── styles/
│   │   └── global.css          # Global styles and CSS variables
│   │
│   └── assets/
│       ├── sponge.png          # Hero background image
│       └── [other images]      # Project images
│
├── public/                     # Static assets
├── package.json                # Dependencies and scripts
├── vite.config.ts              # Vite configuration
├── tsconfig.json               # TypeScript root config
├── tsconfig.app.json           # TypeScript app config
├── tsconfig.node.json          # TypeScript build config
├── eslint.config.js            # ESLint rules
├── Dockerfile                  # Development Docker image
├── index.html                  # HTML template
└── README.md                   # Frontend-specific documentation
```

### Backend Structure: `/sy_api`
```
sy_api/
├── sy_api/                     # Solution folder
│   ├── InstagramAPI/           # Web API project (entry point)
│   │   ├── Controllers/
│   │   │   └── InstagramController.cs    # REST endpoints
│   │   ├── Program.cs          # DI setup, middleware configuration
│   │   ├── appsettings.json    # Configuration
│   │   ├── appsettings.Development.json
│   │   └── InstagramAPI.csproj # Project file
│   │
│   ├── InstagramService/       # Business logic layer
│   │   ├── Services/
│   │   │   └── IInstagramService.cs      # Service interface
│   │   ├── Domain/Entities/
│   │   │   ├── InstagramPostMedia.cs
│   │   │   └── InstagramPostMediaComment.cs
│   │   └── InstagramService.csproj
│   │
│   ├── InstagramInfrastructure/ # External API integration
│   │   ├── InstagramClient.cs  # Meta API HTTP client
│   │   ├── InstagramOptions.cs # Configuration class
│   │   ├── InstagramRoutesConstant.cs
│   │   └── InstagramInfrastructure.csproj
│   │
│   └── sy_api.slnx             # Solution file
│
├── Dockerfile                  # Production Docker image
├── .gitignore
└── README.md
```

---

## Frontend Components

### 1. **Navbar** (`src/components/navbar/Navbar.tsx`)
**Purpose:** Navigation bar for the website
- **Features:**
  - Links to main sections (Sobre mim, Projetos, Contato)
  - Animated entrance effect with Framer Motion
  - Portuguese language support
  - Responsive design
- **Dependencies:** Framer Motion, React Icons
- **Styling:** CSS modules with dark theme

### 2. **Hero Section** (`src/components/hero/Hero.tsx`)
**Purpose:** Landing section with photographer branding
- **Features:**
  - Full-width background image (sponge.png)
  - Main title: "Syella Pinheiro"
  - Service subtitle: "Casamentos • Aniversários • Infantil" (Weddings, Birthdays, Children)
  - Animated fade-in effects
  - Call-to-action potential
- **Styling:** CSS modules with overlay effects

### 3. **About Section** (`src/components/about/About.tsx`)
**Purpose:** Photographer biography and professional background
- **Features:**
  - Professional bio text
  - Image stack layout showcasing portfolio
  - Static placeholder images (uses Unsplash URLs)
  - Professional presentation
- **Structure:** Text column + image column layout

### 4. **Instagram Gallery Component** (`src/components/gallery/Gallery.tsx`)
**Status:** Retained in source but not rendered on the homepage; the albums section is the site's photo gallery.
- **Features:**
  - Fetches real Instagram posts via API
  - Displays up to 12 high-quality photos
  - Filters out videos (only shows image media)
  - React Photo View lightbox for full-image viewing
  - Loading state with spinner animation
  - Error state with user feedback
  - Lazy loading for performance
  - Responsive grid layout
- **API Integration:** Calls `InstagramService.getInstagramPosts()`
- **Data Flow:**
  ```
  Gallery.tsx → InstagramService.tsx → Backend API → Instagram Graph API
  ```

### 5. **Footer** (`src/components/footer/Footer.tsx`)
**Purpose:** Footer with contact and social information
- **Features:**
  - Social media links (Instagram, WhatsApp, Email)
  - Copyright information
  - Contact information
  - Professional styling

---

## Backend Services

### 1. **InstagramAPI Project** (Entry Point)
**Location:** `sy_api/sy_api/InstagramAPI/`

**Purpose:** HTTP API server exposing Instagram functionality

**Key Files:**
- `Program.cs` - Application startup, dependency injection, middleware configuration
- `Controllers/InstagramController.cs` - REST endpoints
- `InstagramAPI.csproj` - Project configuration

**Configuration:**
- CORS enabled for frontend requests
- Swagger/OpenAPI auto-documentation
- Dependency injection container setup
- Hosted on configurable port (typically 5000)

### 2. **InstagramController**
**Location:** `sy_api/sy_api/InstagramAPI/Controllers/InstagramController.cs`

**Main Endpoints:**

| Method | Endpoint | Description | Returns |
|--------|----------|-------------|---------|
| `GET` | `/instagram/posts` | Fetch Instagram media posts | Array of InstagramPostMedia |

**Response Example:**
```json
{
  "data": [
    {
      "id": "123456789",
      "caption": "Beautiful wedding moment",
      "media_url": "https://...",
      "permalink": "https://instagram.com/...",
      "media_type": "IMAGE"
    }
  ]
}
```

### 3. **InstagramService** (Business Logic)
**Location:** `sy_api/sy_api/InstagramService/`

**Purpose:** Core business logic for Instagram operations

**Responsibilities:**
- Data transformation and filtering
- Business rule enforcement
- Service interface definition (`IInstagramService`)

**Key Types:**
- `InstagramPostMedia` - Media post entity
- `InstagramPostMediaComment` - Comment entity

### 4. **InstagramClient** (Infrastructure)
**Location:** `sy_api/sy_api/InstagramInfrastructure/InstagramClient.cs`

**Purpose:** HTTP client for Meta's Instagram Graph API

**Responsibilities:**
- Authenticate with Meta API using access tokens
- Make requests to Instagram Graph API
- Handle API responses and errors
- Rate limiting and retry logic

**Configuration Class:** `InstagramOptions`
- API base URL
- Access tokens
- API version
- Rate limits

**Configuration Routes:** `InstagramRoutesConstant.cs`

---

## Data Models

### Frontend TypeScript Models
**Location:** `src/models/InstagramPost.tsx`

```typescript
type InstagramPost = {
  id: string;                    // Unique post identifier
  caption?: string;              // Post description (optional)
  media_url: string;             // Direct image URL
  permalink: string;             // Instagram post URL
  media_type?: string;           // "IMAGE" | "VIDEO" | "CAROUSEL_ALBUM"
};
```

### Backend DTO Models

#### InstagramPostMedia
Represents a single Instagram media item
```
Properties:
- Id (string)
- Caption (string, nullable)
- MediaUrl (string)
- Permalink (string)
- MediaType (string)
```

#### InstagramPostMediaComment
Represents user comments on Instagram posts
```
Properties:
- Id (string)
- Text (string)
- Username (string)
- Timestamp (DateTime)
```

### Type Safety & Validation
- **Frontend:** TypeScript ensures compile-time type checking
- **Backend:** C# strong typing with validation attributes
- **API Contract:** OpenAPI/Swagger documents expected types

---

## Styling & Design System

### Color Scheme
**CSS Variables** (defined in `styles/global.css`):

| Variable | Value | Usage |
|----------|-------|-------|
| `--bg` | `#0b0b0b` | Background (dark navy) |
| `--text` | `#f5f5f5` | Primary text (off-white) |
| `--accent` | `#c9a96e` | Accent color (gold) |
| `--muted` | `#777` | Secondary text (gray) |

### Typography
**Fonts:**
- **Headers:** Playfair Display (serif, Google Fonts)
  - Letter spacing: 2px
  - Elegant, professional appearance
- **Body Text:** Inter (sans-serif, Google Fonts)
  - Clean, modern, excellent readability

### Visual Hierarchy
1. **Primary Text** (`--text`): Main content
2. **Accent Elements** (`--accent`): Important buttons, highlights
3. **Secondary Text** (`--muted`): Metadata, timestamps, hints
4. **Backgrounds** (`--bg`): Dark theme foundation

### Animation System
**Framework:** Framer Motion
- **Component Animations:** Fade-in, slide-in effects on mount
- **Interactive Animations:** Hover states, button feedback
- **Gallery Animations:** Image transitions, lightbox effects

### Responsive Design
- **Container:** Max-width 1400px centered
- **Breakpoints:** Fluid scaling based on viewport
- **Mobile First:** Base styles mobile-optimized, enhanced on larger screens
- **Images:** CSS object-fit for consistent display

---

## Development Setup & Workflow

### Prerequisites
- **Node.js** 20+ (for frontend)
- **.NET 10.0 SDK** (for backend)
- **Git** for version control
- **Docker** (optional, for containerized development)

### Frontend Development

#### Setup
```bash
cd sy_website
npm install
```

#### Development Server
```bash
npm run dev
```
- Starts Vite dev server on `http://localhost:5173` (or configured port)
- Hot Module Reload (HMR) enabled for instant updates
- Docker: `docker build -t sy-website . && docker run -p 3420:3420 sy-website`

#### Build
```bash
npm run build
```
- Produces optimized production bundle in `dist/`
- Tree-shaking and code splitting enabled
- Source maps generated (optional)

#### Preview Production Build
```bash
npm run preview
```
- Local preview of production bundle

#### Linting
```bash
npm run lint
```
- ESLint checks code quality
- Enforces React best practices

### Backend Development

#### Setup
```bash
cd sy_api/sy_api
dotnet restore
```

#### Development Server
```bash
dotnet run --project InstagramAPI/InstagramAPI.csproj
```
- Starts API on `http://localhost:5000`
- Swagger UI available at `/swagger`
- Hot reload enabled

#### Build
```bash
dotnet build
```

#### Testing
```bash
dotnet test
```

### Environment Variables

**Frontend (.env):**
```
VITE_API_URL=http://localhost:5000
```

**Backend (appsettings.Development.json):**
```json
{
  "Instagram": {
    "AccessToken": "your_meta_access_token",
    "UserId": "instagram_user_id",
    "BaseUrl": "https://graph.instagram.com/v19.0"
  }
}
```

### Running Both Services
**Option 1: Sequential**
```bash
# Terminal 1
cd sy_website && npm run dev

# Terminal 2
cd sy_api/sy_api && dotnet run --project InstagramAPI/InstagramAPI.csproj
```

**Option 2: Docker Compose** (if configured)
```bash
docker-compose up
```

### Development Workflow Best Practices

1. **Feature Branches**
   ```bash
   git checkout -b feature/component-name
   ```

2. **Component Creation** (Frontend)
   - Create folder in `src/components/`
   - Create `.tsx` file with component
   - Create `.css` file with styles
   - Export from component index

3. **API Endpoint Addition** (Backend)
   - Add endpoint in Controller
   - Add service logic
   - Update Swagger docs
   - Test with Swagger UI

4. **Testing During Development**
   - Frontend: Check component visually in dev server
   - Backend: Use Swagger UI to test endpoints
   - Integration: Verify API calls work end-to-end

---

## API Reference

### Base URL
- **Development:** `http://localhost:5000`
- **Production:** Configured per deployment

### Authentication
Current implementation: **No authentication required** (public portfolio)
- Instagram Graph API authentication handled server-side
- Frontend requests require CORS headers only

### Endpoints

#### Get Instagram Posts
```
GET /instagram/posts
```

**Description:** Retrieve Instagram media posts for the photographer's account

**Response Parameters:**
```json
{
  "data": [
    {
      "id": "string",
      "caption": "string (optional)",
      "media_url": "string (URL to image)",
      "permalink": "string (URL to Instagram post)",
      "media_type": "string (IMAGE|VIDEO|CAROUSEL_ALBUM)"
    }
  ]
}
```

**Status Codes:**
- `200 OK` - Successfully retrieved posts
- `400 Bad Request` - Invalid parameters
- `401 Unauthorized` - Invalid Instagram credentials
- `500 Internal Server Error` - Server error

**Example Request:**
```bash
curl http://localhost:5000/instagram/posts
```

**Example Response:**
```json
{
  "data": [
    {
      "id": "123456789",
      "caption": "Beautiful wedding ceremony",
      "media_url": "https://example.com/photo.jpg",
      "permalink": "https://instagram.com/p/ABCD1234/",
      "media_type": "IMAGE"
    },
    {
      "id": "987654321",
      "caption": "Birthday celebration",
      "media_url": "https://example.com/photo2.jpg",
      "permalink": "https://instagram.com/p/WXYZ9876/",
      "media_type": "IMAGE"
    }
  ]
}
```

**Response Headers:**
```
Content-Type: application/json
Access-Control-Allow-Origin: * (CORS)
```

### OpenAPI/Swagger Documentation
- **URL:** `http://localhost:5000/swagger`
- **Format:** OpenAPI 3.0
- **Auto-generated** by Swashbuckle
- **Use Swagger UI** to test endpoints directly

### Rate Limiting
- Instagram Graph API rate limits apply
- Currently handled by Meta API (adjust as needed)
- Monitor X-Rate-Limit headers in responses

### Error Handling
```json
{
  "error": {
    "message": "Error description",
    "code": "ERROR_CODE"
  }
}
```

---

## Deployment & Hosting

### Docker Containerization

#### Frontend Docker Image
**Location:** `sy_website/Dockerfile`

**Base Image:** Node 24 Alpine (lightweight, ~50MB)

**Build:**
```bash
docker build -t sy-website-frontend:latest .
```

**Run:**
```bash
docker run -p 3420:3420 sy-website-frontend:latest
```

**Volume Mounting (Development):**
```bash
docker run -p 3420:3420 -v $(pwd)/src:/app/src sy-website-frontend:latest
```

#### Backend Docker Image
**Location:** `sy_api/Dockerfile`

**Base Image:** .NET 10.0 runtime

**Multi-stage Build:**
- Stage 1: Build application
- Stage 2: Runtime image (smaller, optimized)

**Build:**
```bash
docker build -t sy-website-api:latest .
```

**Run:**
```bash
docker run -p 5000:5000 \
  -e Instagram__AccessToken=your_token \
  -e Instagram__UserId=your_id \
  sy-website-api:latest
```

### Environment Configuration

**Production Environment Variables:**
```
# Frontend
VITE_API_URL=https://api.example.com

# Backend
Instagram__AccessToken=<meta_access_token>
Instagram__UserId=<instagram_user_id>
Instagram__BaseUrl=https://graph.instagram.com/v19.0
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5000
```

### Deployment Scenarios

#### Scenario 1: Cloud Hosting (AWS, Azure, GCP)
1. Push Docker images to container registry
2. Deploy frontend to static host or container service
3. Deploy backend to serverless or container service
4. Configure CDN for static assets
5. Set up SSL/TLS certificates
6. Configure environment variables via platform

#### Scenario 2: Traditional VPS
1. SSH into server
2. Install Docker and Docker Compose
3. Clone repository
4. Configure `.env` files
5. Run `docker-compose up -d`
6. Configure Nginx reverse proxy
7. Set up SSL with Let's Encrypt

#### Scenario 3: Managed PaaS
- **Frontend:** Deploy to Vercel, Netlify, or similar
- **Backend:** Deploy to Railway, Heroku, or cloud app services
- **Database:** Use managed services if needed (future enhancement)

### Performance Optimization
- Frontend: Vite build minification, code splitting
- Backend: ASP.NET Core optimizations, response caching
- Images: Lazy loading, responsive images via CDN
- Caching: Browser caching, API response caching

### Monitoring & Logging
- Application Insights (Azure) or equivalent
- Error tracking service (Sentry, Rollbar)
- Performance monitoring (APM)
- Log aggregation (ELK, Splunk)

### Backup Strategy
- Database backups (if added)
- Configuration backups
- GitHub as source backup
- Media storage backups (Instagram acts as primary source)

---

## Telegram Bot Integration

### Current Behavior

The backend receives real Telegram updates at `POST /api/telegram/webhook`. The configured user's `/shoot <album>` command selects an album for that chat, and subsequent photo uploads are downloaded into that album's folder.

Every webhook call must carry the `X-Telegram-Bot-Api-Secret-Token` header matching `Telegram:WebhookSecretToken` (compared in constant time); a missing or wrong header, or an unset secret, returns `401 Unauthorized`. Updates from any sender other than `Telegram:AllowedUserId` are ignored silently with `200`.

Since Wave 3 every upload is also recorded in the SQLite database (`Photoshoot`, `Photo`, `ChatAlbum` tables):

- Album names from `/shoot` are sanitized into a single folder name and capped at 100 characters.
- `/shoot <name>` creates or reuses the album (names are compared case-insensitively, including accented letters: `Ágata` and `ágata` are the same album) and stores it as the chat's active album in the database, so it survives API restarts. Without a selection, uploads go to the `default` album.
- Regular photos are stored as JPEG. Files sent as documents are accepted only as `image/jpeg`, `image/png` or `image/webp`; anything else is answered with `⚠️ Only JPG, PNG or WEBP images are accepted.` and not stored.
- Files are stored as `{album}/{guid}{ext}` (the original document name is kept only in the database), so files with the same name never overwrite each other.
- Telegram re-delivers an update when the webhook times out or fails. A file whose `file_unique_id` is already recorded **in the active album** is not downloaded again; the bot still replies with the success message. The same photo can still be added to another album after a new `/shoot`.
- If recording the photo in the database fails, the stored file is deleted and the bot replies with the failure message. Database errors during `/shoot` are answered with `⚠️ Failed to set the album. Please try again.` instead of failing the webhook.

Since Wave 4 **originals are never stored**. Each upload is processed (SkiaSharp 3.119.4, MIT license, `Infrastructure/Imaging/SkiaPhotoProcessor.cs`) into two JPEGs:

- **display**: `{album}/{guid}.jpg`, longest side ≤ 2048 px, quality 85. Used for zoom.
- **thumbnail**: `{album}/{guid}_thumb.jpg`, longest side ≤ 600 px, quality 80. Used for covers and grids.

Both are auto-oriented. EXIF (including **GPS**), IPTC and XMP are removed, and the ICC colour profile is kept. Images are never upscaled, transparency is flattened onto white, and inputs over 100 megapixels are rejected. PNG and WEBP documents become JPEG.

JPEGs are decoded at the smallest scale (1/2, 1/4 or 1/8) that still covers 2048 px, and only the first frame of animated images is read. A 45 MP original peaks at about 80 MB of memory. The Linux native library (`SkiaSharp.NativeAssets.Linux.NoDependencies`) is included for Docker hosting.

Telegram bots cannot download files over **20 MB**. Larger documents are answered with `⚠️ File too large for the bot (max 20 MB). Please export a smaller version.` without downloading. If the image cannot be processed, the bot replies with the failure message and nothing is stored.

The local test on 2026-10-08 confirmed the command reply, photo-save reply, and file presence in the configured folder.

### Configuration

Configure these keys through User Secrets in local Development rather than committing credentials or machine-specific paths to `appsettings.json`:

| Key | Purpose |
|---|---|
| `Telegram:BotToken` | BotFather token used for Telegram API requests |
| `Telegram:AllowedUserId` | Numeric Telegram sender ID (`message.from.id`) authorized to use the bot |
| `Telegram:WebhookSecretToken` | Secret matching the webhook registration's `secret_token` and incoming secret header |
| `Telegram:PhotoStoragePath` | Base directory for downloaded files; use an absolute path |
| `ConnectionStrings:SyDatabase` | SQLite connection string for albums/photos with an absolute path (e.g. `Data Source=C:\Users\<you>\AppData\Local\SyPortfolio\sy.db`; SQLite does not expand `%VARIABLES%`, so use the README command, which lets PowerShell expand it). The folder is created on startup. Empty → `{AppContext.BaseDirectory}/sy.db` |

The API project is `sy_api/API/API.csproj`. The local HTTP launch profile uses `http://localhost:5033`. Register the webhook using the current ngrok HTTPS address followed by `/api/telegram/webhook`, with the same webhook secret configured in the API.

### Local Photo Storage Outside Build Output (Windows)

Run the following in PowerShell from the **repository root**:

```powershell
$photoStoragePath = Join-Path $env:LOCALAPPDATA "SyPortfolio\photos"
New-Item -ItemType Directory -Path $photoStoragePath -Force | Out-Null
dotnet user-secrets set "Telegram:PhotoStoragePath" "$photoStoragePath" --project ".\sy_api\API\API.csproj"
Write-Host "Photo folder: $photoStoragePath"
```

This stores the resolved absolute path in the API's User Secrets. It applies to this development machine and must be configured separately on another machine or deployment.

| Setting / album | Resulting location |
|---|---|
| Configured base folder | `%LOCALAPPDATA%\SyPortfolio\photos` |
| Album selected with `/shoot test` | `%LOCALAPPDATA%\SyPortfolio\photos\test` |
| Empty or unset `Telegram:PhotoStoragePath` | `Path.Combine(AppContext.BaseDirectory, "photo-storage")` |
| Typical local Debug fallback | `sy_api\API\bin\Debug\net10.0\photo-storage` |

`AppContext.BaseDirectory` points to the API output directory, which explains the previous location under `bin/Debug/net10.0`. Keeping photos outside that directory avoids tying uploaded files to build output. Changing the setting only changes where subsequent uploads are saved; existing files are not moved automatically.

### Restart and Verify

1. Stop the running API with `Ctrl+C`; leave ngrok running.
2. Restart the API from the repository root using the already-built output:

```powershell
dotnet run --no-build --project ".\sy_api\API\API.csproj" --launch-profile http
```

A storage configuration change alone does not require a rebuild. Omit `--no-build` if the API has not been built or source code has changed.

3. In the bot chat, send `/shoot test` again and wait for `📷 Album set to: test`. Album selection is stored per chat in the database and survives API restarts; without a selection, the folder is `default`.
4. Send one regular photo. The expected successful reply is `📸 Photo saved.`.
5. Open the album folder and confirm the new JPG exists:

```powershell
explorer (Join-Path $env:LOCALAPPDATA "SyPortfolio\photos\test")
```

Each photo produces a `{guid}.jpg` display file and a `{guid}_thumb.jpg` thumbnail. The API creates the album subfolder when saving. If the expected file is missing, inspect the API log entry `Saved Telegram file {FileId} as photo {PhotoId} in album {AlbumId}`.

The [manual local integration record](markdowns/testing-checklist.md#manual-local-integration-validation--2026-10-08) separates this verified upload from the remaining integration checks.

### Public Album API (Waves 3 and 4)

Read-only endpoints for the public portfolio. An album is **public** when it is not the `default` album and has at least one photo. The name typed in `/shoot` is the public album title; the photographer accepts that this name is displayed on the website. Photo URLs use photo ids, never storage paths.

| Route | Response |
|---|---|
| `GET /api/albums` | `200` — `[{ "id", "name", "createdAt", "photoCount", "coverPhotoUrl" }]`, newest first. `name` is the public title supplied after `/shoot`. The cover is the earliest uploaded photo's **thumbnail**. |
| `GET /api/albums/{id}/photos` | `200` — `[{ "id", "url", "thumbnailUrl", "width", "height", "uploadedAt" }]` in upload order. `url` is the display file and `thumbnailUrl` the thumbnail. `width`/`height` are the display size, or `null` for photos stored before Wave 4. `404` if the album does not exist or is not public. |
| `GET /api/photos/{id}/content` | The display image with its stored `Content-Type` and `Cache-Control: public, max-age=31536000, immutable`. `404` if the photo does not exist, belongs to a non-public album, or its file is missing on disk. |
| `GET /api/photos/{id}/thumbnail` | The thumbnail (falls back to the display file for photos stored before Wave 4), with the same visibility, `404` and cache rules as `/content`. |

URLs are relative (`/api/photos/{id}/content`); the website prefixes `VITE_API_URL`. Errors are logged and returned as `ProblemDetails` without internal details. Requests cancelled by the visitor (page closed) are answered `499` and not logged as errors. Removing a photo is currently manual: **delete its row from the `Photos` table** (for example with `sqlite3 sy.db "DELETE FROM Photos WHERE Id = 12;"`), then delete its files (`{guid}.jpg` and `{guid}_thumb.jpg`). Deleting only the files is not enough: the album would still count the photo, and if it was the cover the album card would show a broken image (the content endpoint returns `404` for a missing file).

### Albums on the Website (Wave 4)

The React site (`sy_website`) uses `react-router-dom`:

| Route | Page |
|---|---|
| `/` | Hero (with a scroll cue), Sobre, then **Álbuns** (6 most recent, "Ver todos os álbuns" when there are more). The Albums section is hidden when there are no public albums or the API fails. |
| `/albums` | All albums in a grid ("Novos álbuns em breve." when empty). |
| `/albums/:id` | Thumbnail grid. Clicking a photo opens the display version with zoom (`react-photo-view`). Ends with "Gostou deste trabalho? Fale comigo no WhatsApp". A non-numeric or unknown id shows "Álbum não encontrado". |
| anything else | Redirects to `/`. |

- Albums use the public name supplied after `/shoot` as their title. Dates are shown in pt-BR, in `America/Sao_Paulo` time.
- The navbar links are Álbuns (`/albums`), Sobre (`/#about`) and Contato (`/#contact`, the footer). The home scrolls to the hash.
- `src/config.ts` holds `apiUrl()` (prefixes `VITE_API_URL`, tolerating a trailing slash) and the contact links.
- Frontend tests: `npm test` (Vitest + React Testing Library + jsdom).
- **Production hosting** must serve `index.html` for unknown paths, so deep links like `/albums/12` work (Wave 6).

### Future Enhancements

- Optional public album titles (e.g. a `/title` command)
- Batch upload tracking and metadata handling
- Optional publishing to Instagram
- Additional validation and operational hardening

---

## Contributing Guidelines

### Development Philosophy
This project values:
- **Code Quality:** Clean, readable, well-structured code
- **Type Safety:** Leveraging TypeScript and C# strong typing
- **Component Reusability:** Creating composable, single-responsibility components
- **Performance:** Optimizing bundle size and runtime performance
- **Documentation:** Clear code and inline comments where logic is non-obvious

### Code Standards

#### Frontend (React + TypeScript)
**File Organization:**
```
ComponentName/
├── ComponentName.tsx       # Component logic
├── ComponentName.css       # Component styles
└── [Optional] hooks/       # Custom hooks if needed
```

**Component Template:**
```typescript
import { FC } from 'react';
import styles from './ComponentName.css';

interface ComponentNameProps {
  title: string;
  onClick?: () => void;
}

const ComponentName: FC<ComponentNameProps> = ({ title, onClick }) => {
  return (
    <div className={styles.container}>
      {title}
      {onClick && <button onClick={onClick}>Action</button>}
    </div>
  );
};

export default ComponentName;
```

**Naming Conventions:**
- Components: PascalCase (Header, Gallery, UserProfile)
- Functions: camelCase (getInstagramPosts, handleClick)
- Constants: UPPER_SNAKE_CASE (API_BASE_URL, MAX_ITEMS)
- CSS classes: kebab-case (hero-section, gallery-container)

**Style Guidelines:**
- Use CSS modules for component styles
- Define colors using global CSS variables
- Keep styles scoped to component
- Avoid inline styles

#### Backend (C#)
**Naming Conventions:**
- Classes: PascalCase (InstagramService, UserController)
- Methods: PascalCase (GetInstagramPosts, ProcessMedia)
- Properties: PascalCase (Id, MediaUrl)
- Private fields: camelCase (_logger, _repository)
- Constants: PascalCase (MaxRetries, DefaultTimeout)

**Code Structure:**
```csharp
namespace InstagramAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InstagramController : ControllerBase
{
    private readonly IInstagramService _service;

    public InstagramController(IInstagramService service)
    {
        _service = service;
    }

    [HttpGet("posts")]
    public async Task<ActionResult<IEnumerable<PostMediaDto>>> GetPosts()
    {
        var posts = await _service.GetInstagramPostsAsync();
        return Ok(posts);
    }
}
```

### Git Workflow

#### Branch Naming
- Feature: `feature/feature-name`
- Bug fix: `fix/bug-description`
- Documentation: `docs/doc-name`
- Example: `feature/telegram-bot-integration`

#### Commit Messages
```
[Type] Brief description (50 chars max)

Detailed explanation if needed (wrap at 72 chars)
- Bullet points for multiple changes
- Reference issues: Closes #123
```

**Types:**
- `feat:` New feature
- `fix:` Bug fix
- `docs:` Documentation
- `style:` Code style changes
- `refactor:` Code restructuring
- `perf:` Performance improvements
- `test:` Test addition/modification

#### Pull Request Process
1. Create feature branch from `main`
2. Make changes and commit with descriptive messages
3. Push branch and create Pull Request
4. Add PR description explaining changes
5. Request code review
6. Address feedback
7. Merge after approval
8. Delete feature branch

### Testing Expectations

#### Frontend
- Component rendering tests (Jest, React Testing Library)
- Service function tests (mock API calls)
- Integration tests for critical workflows

#### Backend
- Unit tests for business logic
- Integration tests for API endpoints
- Mock external API calls

**Test Command:**
```bash
# Frontend
npm run test

# Backend
dotnet test
```

### Code Review Checklist
- [ ] Code follows style guidelines
- [ ] No console errors or warnings
- [ ] TypeScript/C# type correctness
- [ ] Logic is readable and maintainable
- [ ] Performance implications considered
- [ ] Tests added/updated
- [ ] Documentation updated
- [ ] No breaking changes to existing functionality

### Adding New Features

#### Frontend Feature Example
1. Create component folder: `src/components/FeatureName/`
2. Create `FeatureName.tsx` and `FeatureName.css`
3. Add TypeScript interfaces if needed
4. Create service function(s) if API calls needed
5. Integrate into parent component (usually `App.tsx`)
6. Update styles with global variables
7. Test in dev server
8. Commit and create PR

#### Backend Endpoint Example
1. Add method to controller
2. Create service method with interface
3. Add DTOs if needed
4. Implement service logic
5. Test with Swagger UI
6. Update API documentation
7. Test frontend integration
8. Commit and create PR

### Performance Considerations
- Lazy load components when possible
- Use React.memo for expensive components
- Optimize images and media
- Monitor bundle size
- Backend: Use async/await, connection pooling
- Caching: Implement where appropriate

### Documentation Updates
- Update README if public API changes
- Add JSDoc/XML comments for public APIs
- Document new environment variables
- Update this file if architecture changes
- Keep comments explaining "why", not "what"

---

## Future Roadmap

### Phase 1: Core Enhancement (Next)
- [ ] **Complete Telegram Bot Integration**
  - Full upload workflow
  - Batch processing
  - Progress notifications

- [ ] **Database Addition**
  - PostgreSQL for persistent storage
  - User management (future expansion)
  - Analytics tracking

- [ ] **Advanced Gallery Features**
  - Event-based filtering
  - Photo collections/albums
  - Video support
  - Carousel handling

### Phase 2: User Experience
- [ ] **Authentication & Admin Panel**
  - Photographer login
  - Content management interface
  - Analytics dashboard

- [ ] **Search & Filter**
  - Gallery search by caption/tags
  - Date range filtering
  - Category filtering

- [ ] **Responsive Improvements**
  - Mobile-optimized interface
  - Touch gestures for gallery
  - Progressive Web App (PWA)

### Phase 3: Marketing & SEO
- [ ] **SEO Optimization**
  - Metadata generation
  - Open Graph tags
  - Sitemap generation

- [ ] **Performance**
  - Image optimization
  - caching strategies
  - CDN integration

- [ ] **Analytics**
  - Visitor tracking
  - Popular galleries
  - Client engagement metrics

### Phase 4: Expansion
- [ ] **Multi-Photographer Support**
  - Portfolio management for multiple photographers
  - Shared gallery features

- [ ] **E-Commerce Integration**
  - Photo ordering/purchasing
  - Print fulfillment

- [ ] **Booking System**
  - Event scheduling
  - Appointment management
  - Payment integration

### Known Limitations & Future Improvements
1. **Current:** Manual environment variable management
   - **Future:** Configuration UI in admin panel

2. **Current:** Instagram Graph API dependency
   - **Future:** Multi-platform support (Facebook, Pinterest)

3. **Current:** No commenting system
   - **Future:** Client reviews/testimonials

4. **Current:** Static about/service sections
   - **Future:** CMS for content management

5. **Current:** Basic error handling
   - **Future:** Comprehensive error tracking and reporting

### Technical Debt & Refactoring
- [ ] Separate API client into reusable library
- [ ] Implement proper error boundaries (React)
- [ ] Add comprehensive logging (frontend & backend)
- [ ] Create shared type library for frontend/backend DTOs
- [ ] Extract configuration management into separate service

---

## Quick Reference

### Essential Commands

**Frontend:**
```bash
npm install        # Install dependencies
npm run dev        # Start dev server
npm run build      # Production build
npm run preview    # Preview build
npm run lint       # Check code quality
```

**Backend:**
```bash
dotnet restore     # Install packages
dotnet run         # Start dev server
dotnet build       # Build project
dotnet test        # Run tests
```

### Important URLs (Development)
- Frontend: `http://localhost:5173` (or configured port)
- Backend API: `http://localhost:5000`
- Swagger UI: `http://localhost:5000/swagger`

### File Paths Quick Access
- Frontend components: `sy_website/src/components/`
- API services: `sy_website/src/services/`
- Backend controllers: `sy_api/sy_api/InstagramAPI/Controllers/`
- Backend services: `sy_api/sy_api/InstagramService/Services/`
- Global styles: `sy_website/src/styles/global.css`
- Configuration: `sy_api/sy_api/InstagramAPI/appsettings.json`

### Support & Questions
- Check existing code for examples
- Review Git history for implementation patterns
- Refer to component comments for non-obvious logic
- Check API documentation in Swagger UI
- Review this file for architecture understanding

---

**Last Updated:** March 2025
**Created By:** Software Architecture Team
**Version:** 1.0
