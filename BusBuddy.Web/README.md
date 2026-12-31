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

## Deploy on Docker VM 100 (`/opt/busbuddy`)

Production/staging Postgres already runs as `busbuddy-db` on the external Docker network `busbuddy` (port 5432 **not** published).

1. Copy `BusBuddy.Web/compose.yaml` into `/opt/busbuddy/compose.yaml` (merge with existing `db` service if present — **do not** publish Postgres).
2. Create `/opt/busbuddy/.env` (mode `600`) with `BUSBUDDY_APP_PASSWORD`, `SYNCFUSION_BUS_BUDDY`, `MAPBOX_TOKEN`.
3. Build and start the web container on the `busbuddy` network:

```bash
cd /opt/busbuddy
docker compose build app
docker compose up -d app
```

4. Run EF migrations once from an admin workstation or migration job against the same database (additive `BlazorTenancyAndIdentity` migration).
5. Place a reverse proxy (Caddy/nginx) in front with HTTPS, HSTS, and WebSocket pass-through for Blazor Server.

The app container runs as a non-root user and expects TLS termination at the proxy (`UseForwardedHeaders` enabled).

## UI Kit

Access pages follow **Essential Blazor UI Kit** Tailwind layouts (SignIn1-style card, ForgotPassword blocks, SignOut confirmation, Access denied adapted from SignOut). Shell uses sidebar + header patterns; students list uses Grid block conventions (search left, read-only grid, 25-row pages).