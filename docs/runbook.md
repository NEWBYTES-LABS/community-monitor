# Operations Runbook — Community Monitor

Scope: VPS deploy, rollback, backups, secret rotation. Stack: Docker Compose
(`db` PostGIS, `api` .NET, `web` nginx SPA, `db-backup`; TLS/routing via caddy-docker-proxy labels on `web`).

## 0. Local development

Prod compose publishes **no ports** and requires an external `proxy_network`
— do not run `docker compose up` alone on a dev machine. Use the dev
override, which restores localhost port bindings and drops the CDP
network/labels:

```bash
cp src/.env.example src/.env   # fill JWT_SECRET, POSTGRES_PASSWORD,
                       # VITE_MAPBOX_ACCESS_TOKEN, AWS_*

# ALWAYS pass both files — dev.yml alone has no build contexts
docker compose -f src/docker-compose.yml -f src/docker-compose.dev.yml up -d --build

./scripts/smoke.sh     # defaults to http://localhost:18091

# tear down (including volumes)
docker compose -f src/docker-compose.yml -f src/docker-compose.dev.yml down -v
```

Local endpoints: web `http://localhost:18091`, api `http://localhost:18090`
(`/healthz`), db `localhost:15432`. All bound to `127.0.0.1`.

The dev override declares `proxy_network` as a plain bridge so the merged
file validates without a host CDP — a `proxy_network` docker network may be
created on your machine; it is unused (no dev service joins it) and can be
deleted freely.

Host-side dev without containers: `npm run dev` in `src/frontend` (vite
:5173) + `dotnet run` in `src/backend` — set
`CORS_ALLOWED_ORIGINS=http://localhost:5173` so the SPA can call the api.

## 1. Deploy

Production deployments run with Docker Compose — either building images from
source using `src/docker-compose.yml`, or pulling your own prebuilt images
using `src/docker-compose.deploy.yml` (`GHCR_IMAGE_PREFIX` and `IMAGE_TAG`).
Configure runtime values in `src/.env` (never commit this file).

Prereqs on host: Docker + Compose plugin, Caddy listening on host :443
with a valid cert for `WEB_DOMAIN` (origin smoke test pins the domain to
127.0.0.1), Cloudflare SSL mode **Full (strict)** if proxied, and host
caddy-docker-proxy with an external `proxy_network` (create once:
`docker network create proxy_network`).

```bash
# Option A: deploy prebuilt images (pull from your container registry)
git pull
export GHCR_IMAGE_PREFIX=ghcr.io/<org>/community-monitor
export IMAGE_TAG=<release-tag-or-sha>
docker compose -f src/docker-compose.deploy.yml pull api web
docker compose -f src/docker-compose.deploy.yml up -d --wait --wait-timeout 120 db
docker compose -f src/docker-compose.deploy.yml run --rm -T migrate   # one-shot EF migrations + seeds
docker compose -f src/docker-compose.deploy.yml up -d --wait --wait-timeout 120
BASE_URL=https://$WEB_DOMAIN ./scripts/smoke.sh

# Option B: build and deploy from source
docker compose -f src/docker-compose.yml up -d --build --wait --wait-timeout 120
BASE_URL=https://$WEB_DOMAIN ./scripts/smoke.sh
```

Migrations run before app traffic when backwards-compatible (INF-004).
Routing/TLS is handled by the host caddy-docker-proxy: `web` carries
`caddy:`/`caddy.reverse_proxy:` labels and joins the external
`proxy_network` (`PROXY_NETWORK_NAME`). Point `WEB_DOMAIN` DNS at the host;
CDP provisions/renews certs automatically. `WEB_DOMAIN` value goes verbatim
into the `caddy:` label — bare domain = auto-HTTPS; prefix `http://` for a
plain-HTTP vhost (dev/internal only).

## 2. Rollback

Tag each deployed image with a release tag or git SHA (`api:<tag>`,
`web:<tag>`), and take a pre-deploy database dump to `backups/` before
applying schema migrations. To roll back manually:

```bash
# With prebuilt images
export GHCR_IMAGE_PREFIX=ghcr.io/<org>/community-monitor
export IMAGE_TAG=<previous-tag-or-sha>
docker compose -f src/docker-compose.deploy.yml pull
docker compose -f src/docker-compose.deploy.yml up -d --wait --wait-timeout 120
BASE_URL=https://$WEB_DOMAIN RESOLVE_IP=127.0.0.1 ./scripts/smoke.sh

# Or when building from source
git checkout <previous-tag-or-sha>
docker compose -f src/docker-compose.yml up -d --build --wait --wait-timeout 120
BASE_URL=https://$WEB_DOMAIN RESOLVE_IP=127.0.0.1 ./scripts/smoke.sh
```

If a migration is incompatible with the previous version, restore the
pre-deploy dump first
(`pg_restore --clean -d "$POSTGRES_DB" < backups/predeploy-....dump` inside
the `db` container), then roll the code back. Keep migrations
backwards-compatible so app rollback alone suffices.

## 3. Backup & restore

`db-backup` writes `pg_dump -Fc` files to the `backup-data` volume
(`./backups` via `-v` inspection or `docker compose -f src/docker-compose.deploy.yml cp`), default daily
(`BACKUP_INTERVAL`), 14-day retention (`BACKUP_KEEP`). Set
`BACKUP_UPLOAD_CMD` for off-host copy, e.g.
`BACKUP_UPLOAD_CMD="rclone copy $1 remote:cm-backups"` (rclone installed on
host or sidecar). Multi-line commands are supported: base64-encode them into
`BACKUP_UPLOAD_CMD_B64` and `backup.sh` decodes it automatically.

Restore:

```bash
docker compose -f src/docker-compose.deploy.yml stop api web
docker compose -f src/docker-compose.deploy.yml exec -T db-backup cat /backups/cm-<ts>.dump \
  | docker compose -f src/docker-compose.deploy.yml exec -T db sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists'
docker compose -f src/docker-compose.deploy.yml start api web
```

Test restores quarterly: restore into a scratch DB and run smoke tests
against it.

## 4. Secret rotation

- `JWT_SECRET`: rotate → all sessions invalidate; update `src/.env`, then
  `docker compose -f src/docker-compose.deploy.yml up -d api`. Active refresh
  tokens are unaffected (opaque, DB-stored) but access tokens die at ≤1h
  anyway; revoke all refresh tokens with `TRUNCATE refresh_tokens` to
  force re-login if compromise is suspected.
- `POSTGRES_PASSWORD`: update `src/.env`, then
  `docker compose -f src/docker-compose.deploy.yml up -d db api db-backup`
  (connection string is injected).
- `GOOGLE_*`, S3 keys: update `src/.env`, then
  `docker compose -f src/docker-compose.deploy.yml up -d api`.
- `VITE_*` (incl. `VITE_MAPBOX_ACCESS_TOKEN`): runtime values injected
  into `/config.js` when the `web` container starts — update the `VITE_*`
  vars in `src/.env` and restart `web` (`docker compose up -d web`; no image
  rebuild required).
- `ADMIN_EMAILS`: update `src/.env`, restart `api`. Grant happens at verified
  Google OAuth login; password-registered accounts never gain admin.

## 5. Health & monitoring

- `GET /healthz` → readiness of API (checks DB).
- Smoke: `./scripts/smoke.sh` against the public base URL.
- Logs: `docker compose -f src/docker-compose.deploy.yml logs -f api` / `web` / `db-backup`.
- Audit trail: `moderation_actions` table; admin UI surface at `/admin`.

## 6. Incident: suspended/abuse

Suspend user via `/admin` (users tab) — takes effect on next request via
`SuspensionMiddleware`. Hide a report via queue — it disappears from all
public endpoints immediately. Every mutation lands in `moderation_actions`
with admin id + reason.
