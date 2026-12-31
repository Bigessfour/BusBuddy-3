# BusBuddy.Web (Blazor)

.NET 10 Blazor Web App (interactive server) for the Lamar RE-2 clerk migration. WPF remains in `BusBuddy.WPF` until cutover.

## Prerequisites

- .NET 10 SDK (`global.json` pins 10.0.405)
- PostgreSQL 16 (Docker or VM `busbuddy-db`)
- Environment variables (never commit values):
  - `SYNCFUSION_BUS_BUDDY` — Syncfusion 36 license
  - `BUSBUDDY_CONNECTION` or `ConnectionStrings__BusBuddy` — Npgsql connection using the **non-superuser** `busbuddy_app` role
  - `MAPBOX_TOKEN` / `Mapbox__AccessToken` — Mapbox GL JS (public token)

## Local development (synthetic data only)

```bash
export SYNCFUSION_BUS_BUDDY='…'
export POSTGRES_PASSWORD='choose-a-local-dev-password'
export BUSBUDDY_CONNECTION="Host=localhost;Port=5432;Database=busbuddy_dev;Username=busbuddy_app;Password=${POSTGRES_PASSWORD}"
export MAPBOX_TOKEN='…'
docker compose -f BusBuddy.Web/compose.dev.yaml up -d
dotnet ef database update --project BusBuddy.Core --startup-project BusBuddy.Web --framework net10.0
dotnet run --project BusBuddy.Web
```

Open `/account/signin`, then `/t/lamar-re2/students`.

### CSS (Tailwind)

Account and shell layouts use compiled Tailwind (not the CDN). After changing Razor markup or `wwwroot/css/tailwind.input.css`:

```bash
cd BusBuddy.Web && npm ci && npm run build:css
```

Docker production builds run the same step during `docker compose build app`.

## Sign-in and cookies

Account pages (`/account/signin`, sign-out, accept-invite) are **static SSR** forms that POST to minimal API endpoints. They do not run on the interactive Blazor Server circuit, so Identity can set auth cookies without `Headers are read-only` failures. Clerk pages (`/t/.../students`, map, invites) stay interactive where Syncfusion components need it.

## First district administrator

The app is **invite-only**. For an empty tenant (no `TenantMemberships` yet), set **once** at startup:

| Variable | Purpose |
| -------- | ------- |
| `BOOTSTRAP_ADMIN_EMAIL` | Email for the first district admin |
| `BOOTSTRAP_ADMIN_PASSWORD` | Strong password (unset from `.env` after first successful boot) |
| `BOOTSTRAP_TENANT_SLUG` | Defaults to `lamar-re2` |

Bootstrap runs only when the tenant exists and has **zero** members. After that, use **Invites** (`/t/lamar-re2/invites`) as a district admin to add clerks.

## Deploy on Docker VM 100 (`/opt/busbuddy`)

Production/staging Postgres already runs as `busbuddy-db` on the external Docker network `busbuddy` (port 5432 **not** published).

1. Copy `BusBuddy.Web/compose.yaml` into `/opt/busbuddy/compose.yaml` (merge with existing `db` service if present — **do not** publish Postgres).
2. Create `/opt/busbuddy/.env` (mode `600`) with at least:
   - `BUSBUDDY_APP_PASSWORD`
   - `SYNCFUSION_BUS_BUDDY`
   - `MAPBOX_TOKEN`
   - `BUSBUDDY_WEB_HOST_PORT=8081` (default in compose; 8080 is often taken on the VM)
   - For first login: `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD` (remove password after boot)
3. Build the image:

```bash
cd /opt/busbuddy
docker compose build app
```

4. Apply EF migrations **once** against the live database (see below) **before** leaving the app running with bootstrap credentials — bootstrap skips quietly if Identity/tenant tables are missing, but the app should not be your only migration step.
5. Start the web container on the `busbuddy` network:

```bash
docker compose up -d app
```

6. Place a reverse proxy (Caddy/nginx) in front with HTTPS, HSTS, and WebSocket pass-through for Blazor Server (proxy to `127.0.0.1:${BUSBUDDY_WEB_HOST_PORT}`).

The app container runs as the base image non-root user (`USER $APP_UID`) and expects TLS termination at the proxy (`UseForwardedHeaders` enabled).

### Data Protection keys (`/keys` volume)

Auth cookies and antiforgery tokens are encrypted with ASP.NET Data Protection keys. In production the app persists keys to **`/keys`** (Docker volume `busbuddy-data-protection` in `compose.yaml`). Override with `BUSBUDDY_DATA_PROTECTION_KEYS_PATH` or `BusBuddy:DataProtectionKeysPath`. **Back up this volume** — losing it invalidates all sessions and resets invite tokens tied to the old key ring.

Keys on disk are **not** encrypted at rest yet; plan a `ProtectKeysWith*` / certificate encryptor before multi-host deployments.

### HTTP vs HTTPS behind the proxy

`BusBuddy:UseHttpsRedirection` defaults to `true`. Docker compose sets `BusBuddy__UseHttpsRedirection=false` when the app listens on plain HTTP on the LAN or Tailscale and a reverse proxy terminates TLS later. Without this, startup logs may warn that the HTTPS port for redirects could not be determined.

### Logs

`appsettings.json` ships with **Serilog → Console** (no secrets, no student PII in default templates). View with `docker compose logs -f app`. Bootstrap and HTTP request logs appear here after deploy.

### Live database migration order (additive, no edits to old migrations)

On a database that already has WPF history, `dotnet ef database update` applies migrations **in timestamp order**, for example:

1. `20261031190000_DropStudentSchedules` (and any earlier pending migrations)
2. `DriverSchoolBusEndorsement`, `RouteAideName`, `DutyEvents`, …
3. `20261231001840_BlazorTenancyAndIdentity` — **additive only**: new Identity/tenant tables, `TenantId` columns with defaults, Postgres backfill to Lamar RE-2; no drops of clerk domain tables.

**Safety:** `BlazorTenancyAndIdentity` does not remove or rename existing student/route/bus schema from prior migrations; it extends the model for multi-tenancy and Identity. Review the migration file before production if your DB has non-standard data.

### Running migrations on the VM

The published image includes a self-contained **`efbundle`** binary (built in `BusBuddy.Web/Dockerfile`). Run it from the same network as Postgres, with the same connection string the app uses:

```bash
docker compose run --rm \
  -e BUSBUDDY_CONNECTION="Host=busbuddy-db;Port=5432;Database=busbuddy;Username=busbuddy_app;Password=${BUSBUDDY_APP_PASSWORD}" \
  --entrypoint /app/efbundle \
  app
```

Or from a workstation with .NET 10 SDK:

```bash
dotnet ef database update \
  --project BusBuddy.Core \
  --startup-project BusBuddy.Web \
  --framework net10.0 \
  --connection "$BUSBUDDY_CONNECTION"
```

To generate a one-off bundle locally:

```bash
dotnet ef migrations bundle \
  --project BusBuddy.Core \
  --startup-project BusBuddy.Core \
  --framework net10.0 \
  --self-contained \
  --runtime linux-x64 \
  -o ./efbundle
```

## UI Kit

Access pages follow **Essential Blazor UI Kit** Tailwind layouts (SignIn1-style card, ForgotPassword blocks, SignOut confirmation, Access denied adapted from SignOut). Shell uses sidebar + header patterns; students list and invites use Grid block conventions (search/filters, paging, action columns).