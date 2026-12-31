<div align="center">

<h1>
  <img src="https://api.iconify.design/lucide/map-pinned.svg?color=%238c52ff" alt="" width="30" height="30" align="center" />
  &nbsp;Community Monitor
</h1>

### Open-source, white-label civic reporting platform for cities and communities

Citizens report water, road, lighting, internet, and public-service issues on an interactive map and track them from submission to resolution — anonymously, transparently, and in any city.

<br>

[![License: AGPL-3.0](https://img.shields.io/badge/License-AGPL--3.0-8c52ff?style=for-the-badge&logo=gnu&logoColor=white)](./LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![PostGIS](https://img.shields.io/badge/PostGIS-18--3.6-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)
![Mapbox GL](https://img.shields.io/badge/Mapbox-GL_JS-000000?style=for-the-badge&logo=mapbox&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white)

<br>

[Quick Start](#quick-start) · [Features](#key-features) · [Architecture](#architecture) · [Customization](#white-label-customization) · [Configuration](#configuration) · [Deployment](#deployment) · [License](#license--attribution)

</div>

---

## <img src="https://api.iconify.design/lucide/sparkles.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Why Community Monitor?

Most civic issue trackers are rigid, tied to a single municipality, or expose residents' personal data. **Community Monitor** gives any city, neighborhood group, or civic organization a **production-hardened, white-label map** they can deploy in minutes and configure entirely via environment variables.

### <img src="https://api.iconify.design/lucide/workflow.svg?color=%238c52ff" alt="" width="16" height="16" align="center" />&nbsp; Report Lifecycle

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/assets/diagrams/lifecycle-dark.svg" />
  <source media="(prefers-color-scheme: light)" srcset="./docs/assets/diagrams/lifecycle-light.svg" />
  <img alt="Report Lifecycle: Pin on Map, Social, Authority, Resolved, with Community Verification and Admin Moderation" src="./docs/assets/diagrams/lifecycle-light.svg" width="100%" />
</picture>

> [!NOTE]
> **Privacy by default:** Public maps, heatmaps, and zone aggregates **never** expose a reporter's name, alias, email, or phone number. Accounts exist strictly inside the platform for moderation, rate limiting, and trust scoring.

---

## <img src="https://api.iconify.design/lucide/layers.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Key Features

| Citizen Experience | Trust & Moderation | White-Label & Operations |
|---|---|---|
| <img src="https://api.iconify.design/lucide/map.svg?color=%238c52ff" alt="" width="14" height="14" /> **Interactive Map** — Clustered pins, density heatmap, and neighborhood zone polygons | <img src="https://api.iconify.design/lucide/trending-up.svg?color=%238c52ff" alt="" width="14" height="14" /> **Trust-Weighted Scoring** — Gamified reporter levels weight active zones and points | <img src="https://api.iconify.design/lucide/palette.svg?color=%238c52ff" alt="" width="14" height="14" /> **Runtime Branding** — `/config.js` rebrands apps with a container restart (no rebuild) |
| <img src="https://api.iconify.design/lucide/search.svg?color=%238c52ff" alt="" width="14" height="14" /> **Smart Filtering** — Filter by category, internet provider, or geocoded address search | <img src="https://api.iconify.design/lucide/sliders-horizontal.svg?color=%238c52ff" alt="" width="14" height="14" /> **Admin Panel** — Manage visibility, status transitions, users, severities, and activity logs | <img src="https://api.iconify.design/lucide/compass.svg?color=%238c52ff" alt="" width="14" height="14" /> **City-Agnostic Maps** — Configurable center, zoom, bounds, country filter, and GeoJSON zones |
| <img src="https://api.iconify.design/lucide/shield-check.svg?color=%238c52ff" alt="" width="14" height="14" /> **Flexible Auth** — Email/password, Google OAuth, and optional WhatsApp OTP codes | <img src="https://api.iconify.design/lucide/ban.svg?color=%238c52ff" alt="" width="14" height="14" /> **Anti-Abuse Controls** — Rate limiting, spatial duplicate detection, and reCAPTCHA v3 | <img src="https://api.iconify.design/lucide/lock.svg?color=%238c52ff" alt="" width="14" height="14" /> **Hardened Containers** — Non-root, `read_only`, `cap_drop: ALL`, CSP headers |
| <img src="https://api.iconify.design/lucide/camera.svg?color=%238c52ff" alt="" width="14" height="14" /> **Private Evidence** — Client-side EXIF stripping + pre-signed S3 photo/PDF uploads | <img src="https://api.iconify.design/lucide/file-check.svg?color=%238c52ff" alt="" width="14" height="14" /> **Full Audit Trail** — Every moderation action recorded with admin ID and reason | <img src="https://api.iconify.design/lucide/rotate-ccw.svg?color=%238c52ff" alt="" width="14" height="14" /> **Safe Deploys** — Pre-deploy `pg_dump`, one-shot EF migrations, smoke gate, auto-rollback |
| <img src="https://api.iconify.design/lucide/globe.svg?color=%238c52ff" alt="" width="14" height="14" /> **i18n & PWA** — Spanish/English (`es` / `en`), light/dark/system theme, installable app | <img src="https://api.iconify.design/lucide/badge-check.svg?color=%238c52ff" alt="" width="14" height="14" /> **Consent Tracking** — Records accepted privacy notice and terms versions per account | <img src="https://api.iconify.design/lucide/file-text.svg?color=%238c52ff" alt="" width="14" height="14" /> **Dynamic Legal Docs** — Operator name and contacts injected directly into legal pages |

---

## <img src="https://api.iconify.design/lucide/network.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Architecture

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/assets/diagrams/architecture-dark.svg" />
  <source media="(prefers-color-scheme: light)" srcset="./docs/assets/diagrams/architecture-light.svg" />
  <img alt="System and Privacy Architecture: Browser/PWA, caddy-docker-proxy, web nginx, .NET 10 API, migrate job, PostgreSQL/PostGIS, S3 storage, db-backup, and optional integrations" src="./docs/assets/diagrams/architecture-light.svg" width="100%" />
</picture>

| Layer | Technology | Role |
|---|---|---|
| <img src="https://cdn.simpleicons.org/react/61DAFB" alt="" width="15" height="15" /> **Frontend** | React 19, Vite, TypeScript, TanStack Query, Mapbox GL | Interactive map SPA, PWA, EXIF stripping, runtime `/config.js` |
| <img src="https://cdn.simpleicons.org/dotnet/512BD4" alt="" width="15" height="15" /> **Backend** | .NET 10 Minimal API, EF Core, NetTopologySuite | REST endpoints, auth/JWT/refresh, geospatial validation, moderation |
| <img src="https://cdn.simpleicons.org/postgresql/4169E1" alt="" width="15" height="15" /> **Database** | PostgreSQL 18 + PostGIS 3.6 | Geospatial queries, neighborhood polygons, sessions, audit logs |
| <img src="https://api.iconify.design/lucide/hard-drive.svg?color=%23569A31" alt="" width="15" height="15" /> **Storage** | S3-compatible object storage | Decoupled photo & PDF evidence via short-lived pre-signed URLs |
| <img src="https://cdn.simpleicons.org/caddy/1F88C0" alt="" width="15" height="15" /> **Edge & Infra** | `nginx-unprivileged`, `caddy-docker-proxy`, Docker Compose | Reverse proxy, CSP/security headers, auto-HTTPS, hardened runtime |

---

## <img src="https://api.iconify.design/lucide/rocket.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Quick Start

**Prerequisites:** Docker + Compose plugin v2. *(For host-side dev without containers: .NET 10 SDK and Node.js 24.)*

### 1. Clone and configure

```bash
git clone https://github.com/NEWBYTES-LABS/community-monitor.git
cd community-monitor
cp src/.env.example src/.env
```

Fill in the required values in `src/.env`: `JWT_SECRET` (32+ random characters), `POSTGRES_PASSWORD`, `VITE_MAPBOX_ACCESS_TOKEN`, and `AWS_*` (S3 bucket and credentials).

### 2. Start the full local stack

```bash
docker compose -f src/docker-compose.yml -f src/docker-compose.dev.yml up -d --build
```

### 3. Verify health

```bash
./scripts/smoke.sh
```

| Service | Local URL |
|---|---|
| <img src="https://api.iconify.design/lucide/globe.svg?color=%238c52ff" alt="" width="14" height="14" /> Web App | `http://localhost:18091` |
| <img src="https://api.iconify.design/lucide/activity.svg?color=%238c52ff" alt="" width="14" height="14" /> API Health | `http://localhost:18090/healthz` |
| <img src="https://api.iconify.design/lucide/database.svg?color=%238c52ff" alt="" width="14" height="14" /> PostgreSQL / PostGIS | `localhost:15432` |

To stop and remove local volumes:

```bash
docker compose -f src/docker-compose.yml -f src/docker-compose.dev.yml down -v
```

---

## <img src="https://api.iconify.design/lucide/palette.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; White-Label Customization

Deploy the **exact same Docker images** for any city or organization — no fork modifications required for branding or geography.

> [!TIP]
> **No rebuild needed:** All `VITE_*` variables are written into `/config.js` when the `web` container starts. Update your `src/.env` and restart the stack to apply changes instantly.

| Step | What to Configure | Key Variables / Files |
|---|---|---|
| **1. Brand & Theme** | App title, operator name, link, logo, colors, city label | `APP_NAME`, `VITE_APP_NAME`, `APP_COMPANY`, `VITE_APP_COMPANY`, `VITE_APP_COMPANY_URL`, `VITE_APP_LOGO_URL` *(blank renders text)*, `VITE_LOCALITY_NAME`, `VITE_THEME_*` |
| **2. Map & Bounds** | Center point, zoom levels, country filter, allowed bounding box | `VITE_MAP_DEFAULT_*`, `VITE_MAP_MIN_ZOOM`, `VITE_MAP_MAX_ZOOM`, `VITE_MAP_COUNTRY`, `VITE_MAP_BOUNDS_*`, `SERVICE_AREA_*` |
| **3. City Zones** | Neighborhood/district polygons (`Polygon` / `MultiPolygon` GeoJSON) | Bundled `colonias.geojson` ships empty by default — place a file in `src/seed/` and set `ZONES_SEED_FILE=/app/Data/CustomSeed/<file>.geojson`, or replace `src/backend/CommunityMonitor.Api/Data/Seed/colonias.geojson` |
| **4. Legal Notices** | Privacy notice, terms, cookie policy, and operator contact details | `VITE_CONTACT_EMAIL`, `VITE_CONTACT_PHONE`, plus `src/frontend/src/locales/{es,en}/legal.json` |
| **5. Attribution** | Required AGPLv3 upstream credit (kept separate from operator brand) | Preserve [src/frontend/src/attribution.ts](./src/frontend/src/attribution.ts) — see [NOTICE](./NOTICE) |

---

## <img src="https://api.iconify.design/lucide/sliders-horizontal.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Configuration

### Essential Variables

| Variable | Scope | Description |
|---|---|---|
| `JWT_SECRET` | Required | Signing key (≥32 characters) |
| `POSTGRES_PASSWORD` | Required | PostgreSQL password |
| `VITE_MAPBOX_ACCESS_TOKEN` | Required | Mapbox public `pk.*` token (runtime) |
| `AWS_S3_BUCKET_NAME` + `AWS_*` | Required | S3-compatible bucket, region, and credentials for evidence |
| `S3_PUBLIC_ORIGIN` | Prod required | Bucket origin added to web Content-Security-Policy |
| `WEB_DOMAIN` | Prod required | Public domain for Caddy (bare domain = auto-HTTPS) |
| `APP_BASE_URL` | Prod required | Public base URL used in welcome and password-reset emails |
| `PROXY_NETWORK_NAME` | Prod required | External Docker network shared with `caddy-docker-proxy` |

<details>
<summary><img src="https://api.iconify.design/lucide/list.svg?color=%238c52ff" alt="" width="14" height="14" />&nbsp;<strong>Full environment variable reference</strong> (matches <code>src/.env.example</code>)</summary>

<br>

#### Core & Security

| Variable | Default | Description |
|---|---|---|
| `POSTGRES_DB` / `POSTGRES_USER` | `community_monitor` / `postgres` | Database name and user |
| `CORS_ALLOWED_ORIGINS` | *(empty)* | Comma-separated origins; empty = same-origin only |
| `ADMIN_EMAILS` | *(empty)* | Emails granted `Admin` role on verified Google login |
| `ADMIN_SEED_EMAIL` / `ADMIN_SEED_PASSWORD` | *(empty)* | Optional initial admin seeded by the `migrate` job |
| `RATE_LIMIT_PER_HOUR` | `60` | Per-user/IP report rate limit |
| `REPORTS_PER_DAY` / `REPORTS_PER_DAY_PER_PHONE` | `10` / `25` | Daily report creation quotas |
| `REPORT_DUPLICATE_RADIUS_METERS` | `100` | Spatial duplicate check radius (meters) |

#### Branding & Legal Contact

| Variable | Default | Description |
|---|---|---|
| `APP_NAME` / `VITE_APP_NAME` | `Community Monitor` | Display name in UI, page titles, and emails |
| `APP_COMPANY` / `VITE_APP_COMPANY` | `Community Monitor` | Operator / data controller name |
| `VITE_APP_COMPANY_URL` | *(empty)* | Operator website URL (`http` / `https` only) |
| `VITE_APP_LOGO_URL` | *(empty)* | Operator logo URL (blank renders operator name as text) |
| `VITE_LOCALITY_NAME` | `Your City` | City or service-area label |
| `VITE_CONTACT_EMAIL` / `VITE_CONTACT_PHONE` | *(empty)* | Privacy & legal contact details substituted into legal docs |
| `VITE_CURRENCY` | `USD` | ISO currency code for structured data metadata |
| `VITE_THEME_PRIMARY_COLOR` / `VITE_THEME_SECONDARY_COLOR` | `#8c52ff` / `#64748b` | Hex accent colors |

#### Map & Service Area

| Variable | Default | Description |
|---|---|---|
| `VITE_MAP_DEFAULT_LAT` / `VITE_MAP_DEFAULT_LNG` | `0` / `0` | Initial map center coordinates |
| `VITE_MAP_DEFAULT_ZOOM` / `MIN_ZOOM` / `MAX_ZOOM` | `2` / `2` / `19` | Initial and allowed zoom levels |
| `VITE_MAP_COUNTRY` | *(empty)* | Optional ISO 3166-1 alpha-2 geocoding country filter |
| `VITE_MAP_BOUNDS_WEST` / `SOUTH` / `EAST` / `NORTH` | `-180` / `-85` / `180` / `85` | Frontend map bounds |
| `SERVICE_AREA_MIN_LAT` / `MAX_LAT` / `MIN_LNG` / `MAX_LNG` | `-90` / `90` / `-180` / `180` | Backend coordinate validation bounds |
| `ZONES_SEED_FILE` | *(bundled seed)* | Optional path override inside `/app/Data/` (mount custom files via `src/seed/` → `/app/Data/CustomSeed/<file>.geojson`) |

#### Storage, Auth, Notifications & Backups

| Variable | Default | Description |
|---|---|---|
| `AWS_BASE_PATH` / `S3_ENDPOINT` | *(empty)* | Optional S3 key prefix and custom endpoint |
| `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` | *(empty)* | Enables Google OAuth sign-in |
| `VITE_RECAPTCHA_SITE_KEY` / `RECAPTCHA_SECRET_KEY` / `RECAPTCHA_MIN_SCORE` | *(empty)* / `0.5` | Enables Google reCAPTCHA v3 |
| `MAILGUN_ENDPOINT` / `MAILGUN_DOMAIN` / `MAILGUN_SECRET` | `api.mailgun.net` | Enables transactional email delivery |
| `MAIL_FROM_NAME` / `MAIL_FROM_ADDRESS` / `MAIL_REPLY_ADDRESS` | *(empty)* | Sender and reply-to headers |
| `WHATSAPP_ACCESS_TOKEN` / `WHATSAPP_PHONE_NUMBER_ID` | *(empty)* | Enables WhatsApp Cloud API OTP codes |
| `WHATSAPP_TEMPLATE_NAME` / `LANGUAGE` / `OTP_BUTTON` / `API_VERSION` | `es_MX` / `true` / `v26.0` | WhatsApp OTP template configuration |
| `OTP_CODE_TTL_MINUTES` / `OTP_PER_PHONE_PER_DAY` / `PASSWORD_RESET_TTL_MINUTES` | `10` / `5` / `60` | Auth token TTLs and daily OTP quota |
| `VITE_CF_BEACON_TOKEN` | *(empty)* | Optional Cloudflare Web Analytics token |
| `BACKUP_INTERVAL` / `BACKUP_KEEP` / `BACKUP_UPLOAD_CMD` | `86400` / `14` / *(empty)* | Automated `pg_dump` schedule, retention, and off-host upload |

Templates: [src/.env.example](./src/.env.example) · [src/frontend/.env.example](./src/frontend/.env.example) · [src/backend/CommunityMonitor.Api/.env.example](./src/backend/CommunityMonitor.Api/.env.example)

</details>

---

## <img src="https://api.iconify.design/lucide/terminal.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Development & Testing

### Host-Side Development

```bash
# Terminal 1 — Frontend (Vite on :5173)
cd src/frontend && npm ci && npm run dev

# Terminal 2 — Backend (.NET 10 API)
cd src/backend && dotnet run --project CommunityMonitor.Api
```

Set `CORS_ALLOWED_ORIGINS=http://localhost:5173` when running Vite against the containerized API.

### Pre-Commit Validation & Tests

Run the full pre-commit validation gate (lint, format, typecheck, build, tests, Semgrep, and `docker compose config`):

```bash
./scripts/validate.sh
```

```bash
# Frontend
cd src/frontend
npm run lint && npm run format:check && npm run typecheck && npm run build
npm test -- --coverage

# Backend (unit tests only; omit --filter to run PostGIS Testcontainers)
cd src/backend
dotnet restore CommunityMonitor.slnx --locked-mode
dotnet format CommunityMonitor.slnx --no-restore --verify-no-changes --severity warn
dotnet build CommunityMonitor.slnx -c Release --no-restore --warnaserror
dotnet test CommunityMonitor.slnx -c Release --no-build --filter "Category!=Integration"
```

<details>
<summary><img src="https://api.iconify.design/lucide/folder-tree.svg?color=%238c52ff" alt="" width="14" height="14" />&nbsp;<strong>Repository structure</strong></summary>

```text
src/
  backend/                 .NET 10 Minimal API + xUnit tests (Testcontainers PostGIS)
    CommunityMonitor.Api/
    CommunityMonitor.Tests/
  frontend/                React 19 + Vite + TypeScript + Mapbox GL SPA
    src/attribution.ts     Upstream AGPLv3 attribution & URL safety helpers
    src/layout/            App shell, navigation, operator & attribution footer
    src/legal/             Legal document renderer & env variable substitution
    src/locales/           es/en i18n bundles (common + legal namespaces)
    src/map/               Clusters, heatmap, zone polygons, report form
    src/pages/             Map, auth, my-reports, admin, password reset
    nginx/                 Runtime /config.js entrypoint & CSP templates
  docker-compose.yml       Base compose definition (builds from source; deploy uses docker-compose.deploy.yml)
  docker-compose.deploy.yml  Production host stack (pulls ghcr.io images)
  docker-compose.dev.yml   Localhost port overrides for development
  .env.example             Full environment variable template
scripts/                   validate.sh · smoke.sh · backup.sh
docs/                      DESIGN.md · PRODUCT.md · TRADEMARKS.md · runbook.md · assets/diagrams/
.github/
  ISSUE_TEMPLATE/          Bug report & feature request forms
  CONTRIBUTING.md          Workflow, coding standards & CLA
  SECURITY.md              Private disclosure & deployment security tips
  pull_request_template.md PR checklist template
LICENSE · NOTICE           AGPL-3.0 text, §7(b) attribution, Mapbox linking exception
```

</details>

---

## <img src="https://api.iconify.design/lucide/cloud-upload.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Deployment

Deploy in production with Docker Compose using either:

- **`src/docker-compose.yml`** — builds the `api` and `web` images directly from source on the host (includes one-shot `migrate` service).
- **`src/docker-compose.deploy.yml`** — pulls your own prebuilt container images (`GHCR_IMAGE_PREFIX` and `IMAGE_TAG`) and runs `migrate` via the `migrate` profile before starting `api` and `web`.

`src/docker-compose.deploy.yml` binds only loopback (`127.0.0.1:${SMOKE_PORT:-18091}`) for origin smoke checks; public traffic terminates at host `caddy-docker-proxy` on `proxy_network`. Configure all required secrets and branding variables in `src/.env` (never commit `.env`), then verify the deployment with `./scripts/smoke.sh`.

Full operations guide (deploy, rollback, backups, secret rotation): [docs/runbook.md](./docs/runbook.md).

---

## <img src="https://api.iconify.design/lucide/users.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; Contributing & Security

| | Guide | What You'll Find |
|---|---|---|
| <img src="https://api.iconify.design/lucide/git-pull-request.svg?color=%238c52ff" alt="" width="15" height="15" /> **Contributing** | [CONTRIBUTING.md](./.github/CONTRIBUTING.md) | Contribution workflow, coding standards, validation gate, and CLA |
| <img src="https://api.iconify.design/lucide/shield.svg?color=%238c52ff" alt="" width="15" height="15" /> **Security** | [SECURITY.md](./.github/SECURITY.md) | Private vulnerability disclosure channels (please do **not** open public issues) and deployment security tips |

---

## <img src="https://api.iconify.design/lucide/scale.svg?color=%238c52ff" alt="" width="18" height="18" align="center" />&nbsp; License & Attribution

| Option | Terms |
|---|---|
| <img src="https://api.iconify.design/lucide/scale.svg?color=%238c52ff" alt="" width="15" height="15" /> **Open Source** ([AGPL-3.0-or-later](./LICENSE)) | Free to use, fork, modify, and self-host. Network deployments must share modifications under AGPLv3 and **preserve the `"Powered by Community Monitor by Newbytes Labs · AGPL-3.0"` attribution** (AGPLv3 §7(b)). Includes an explicit **Mapbox GL JS linking exception** (§7) — see [NOTICE](./NOTICE). |
| <img src="https://api.iconify.design/lucide/building.svg?color=%238c52ff" alt="" width="15" height="15" /> **Commercial White-Label** | Remove upstream attribution or host/distribute proprietary modifications without copyleft disclosure. Contact `contacto@newbyteslabs.com` or visit [newbyteslabs.com](https://newbyteslabs.com). |

Trademarks, logos, and operator contact details are governed separately by [TRADEMARKS.md](./docs/TRADEMARKS.md).

---

<div align="center">

Built and maintained by **[Newbytes Labs](https://newbyteslabs.com)**

Licensed under **[AGPL-3.0-or-later](./LICENSE)** · Required Attribution in **[NOTICE](./NOTICE)**

</div>
