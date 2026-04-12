# Anchor

[![Build](https://github.com/probycode/anchor/actions/workflows/docker.yml/badge.svg)](https://github.com/probycode/anchor/actions/workflows/docker.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![GHCR](https://img.shields.io/badge/ghcr.io-probycode%2Fanchor-blue?logo=docker)](https://github.com/probycode/anchor/pkgs/container/anchor)

A Docker → Cloudflare DNS sidecar. Anchor watches your Docker hosts and a list of static devices, then automatically manages **Cloudflare DNS records** and **Cloudflare Tunnel ingress rules** based on simple container labels. Optional integration with **Uptime Kuma** auto-creates and removes monitors as services come and go.

Built with .NET 10 (ASP.NET Core API) and a React + Vite UI, packaged as a single Docker image.

## Features

- Watches one or more Docker hosts (local socket or remote `tcp://`)
- Creates / updates / deletes Cloudflare DNS records as containers start and stop
- Manages Cloudflare Tunnel ingress rules for `external` services
- Supports static (non-Docker) devices like printers, NAS, routers
- Optional Uptime Kuma monitor sync via labels
- Web UI for status, services, and event history
- Optional Grafana Loki log sink
- Orphan grace period to avoid flapping during deploys
- Manual "Sync Now" button to trigger reconciliation on demand

## Quick start

1. Create a Cloudflare API token with `Zone:DNS:Edit` and `Account:Cloudflare Tunnel:Edit` permissions.
2. Copy `docker-compose.yml`, fill in your domain / IPs / hosts, and create a `.env` next to it:

   ```env
   CF_API_TOKEN=...
   CF_ACCOUNT_ID=...
   CF_TUNNEL_ID=...
   ```

3. `docker compose up -d` and open <http://localhost:3000>.

## Container labels

Add these labels to any container you want Anchor to manage:

| Label | Required | Description |
|---|---|---|
| `anchor.name` | yes | Subdomain to create (e.g. `grafana` → `grafana.example.com`) |
| `anchor.access` | yes | `internal` (LAN A record) or `external` (Cloudflare Tunnel) |
| `anchor.domain` | no | Full domain override instead of `<name>.<base-domain>` |
| `anchor.tunnel.service` | no | Override tunnel ingress target for `external` services |

### Optional Uptime Kuma monitor labels

| Label | Description |
|---|---|
| `anchor.monitor.type` | Monitor type (e.g. `http`, `ping`) |
| `anchor.monitor.url` | URL or host to probe |
| `anchor.monitor.interval` | Check interval in seconds |
| `anchor.monitor.retries` | Retry count before marking down |
| `anchor.monitor.notifications` | Comma-separated notification IDs |

## Configuration

All configuration is via environment variables:

| Variable | Required | Default | Description |
|---|---|---|---|
| `ANCHOR_BASE_DOMAIN` | yes | — | Base domain for generated records |
| `ANCHOR_LOCAL_IP` | yes | — | LAN IP used for `internal` A records |
| `CF_API_TOKEN` | yes | — | Cloudflare API token |
| `CF_ACCOUNT_ID` | yes | — | Cloudflare account ID |
| `CF_TUNNEL_ID` | yes | — | Cloudflare Tunnel ID |
| `CF_TUNNEL_NAME` | no | — | Tunnel name (cosmetic) |
| `ANCHOR_HOSTS` | no | local socket | JSON array of Docker hosts to watch |
| `ANCHOR_STATIC_SERVICES` | no | `[]` | JSON array of static (non-Docker) services |
| `ANCHOR_TUNNEL_SERVICE` | no | `http://traefik:80` | Default tunnel ingress target |
| `ANCHOR_SYNC_INTERVAL` | no | `60` | Reconciliation interval (seconds) |
| `ANCHOR_ORPHAN_GRACE_PERIOD` | no | `300` | Seconds to wait before removing records for stopped containers |
| `ANCHOR_LOG_LEVEL` | no | `info` | `debug` / `info` / `warn` / `error` |
| `ANCHOR_UI_PORT` | no | `3000` | UI / API port |
| `ANCHOR_UPTIME_KUMA_URL` | no | — | Enables Uptime Kuma integration if set |
| `ANCHOR_UPTIME_KUMA_USERNAME` | no | — | Uptime Kuma username |
| `ANCHOR_UPTIME_KUMA_PASSWORD` | no | — | Uptime Kuma password |
| `LOKI_URL` | no | — | Optional Grafana Loki sink |

See `docker-compose.yml` for a complete example.

## Building from source

```bash
docker build -t anchor:local .
```

The Dockerfile builds the React UI and the .NET API in separate stages and produces a single ~100MB Alpine-based image.

## Development

Run the API and UI separately for fast iteration:

```bash
# UI (http://localhost:5173, proxied to the API)
cd ui
npm install
npm run dev

# API (http://localhost:3000)
cd src/Anchor.Api
dotnet run
```

## Contributing

Issues and pull requests are welcome. For non-trivial changes, please open an issue first to discuss what you'd like to change.

## License

[MIT](LICENSE)
