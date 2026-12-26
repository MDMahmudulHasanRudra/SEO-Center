# SEO Center

Our own SEO workspace: keywords, rank tracking, site audits, backlinks, domains, Search Console, Google Analytics, AI visibility, local SEO, reports, an AI agent and an MCP server.

The server is written in .NET 10 with PostgreSQL. The interface comes from [OpenSEO](https://github.com/every-app/open-seo) (MIT). Its copyright notice is in `docs/OPEN-SEO-LICENSE.txt` and must stay.

## Start

Install [Docker Desktop](https://www.docker.com/products/docker-desktop/), open a terminal in this folder and run:

```powershell
docker compose up -d --build
```

Open http://localhost:8080 and sign up. The first account becomes the administrator; everyone else joins by invitation. The first minutes in the app walk you through the rest.

## Connect services

Nothing is needed to begin. These work without any account: website check, keyword ideas, free tools, website profile, site monitor and the map of nearby businesses.

Everything else is connected inside the app, on the **Integrations** page. Paste any key into **Quick connect** and the app finds out what it is for, or follow **Set up everything free** step by step. Each card shows what it unlocks, whether it is free, and the steps to get its key. A key is tried before it is saved, works at once, is stored encrypted, and is checked again every 6 hours. Only an owner or admin can change it.

| Connect | To get | Cost |
| --- | --- | --- |
| Google | Real clicks, positions and visitors of your own website | Free |
| Google speed tests | Page speed and how fast real visitors found it | Free |
| AI helper (Gemini, Groq, OpenRouter, Chithii AI, Ollama and others) | The assistant, reports, suggestions | Some have a free plan |
| Bing Webmaster Tools | Links to your own website | Free |
| Email, Telegram, Discord, Slack, ntfy | Alerts and the weekly report | Free |
| DataForSEO | Exact search volumes, difficulty, any website's backlinks, AI answers | Paid |

To look around with made-up numbers instead, copy `.env.example` to `.env`, set `DATAFORSEO_API_KEY=sample` and `OPENROUTER_API_KEY=sample`, and run the start command again. Empty them to go back.

Settings, Data spend shows what the paid services charged.

## Autopilot

Tell it once what you sell and to whom. It then finds businesses in open data, reads their websites, writes to them from your own mailbox, answers simple questions and hands interested people to Chithii. It also improves the titles, descriptions and articles of your website and undoes what did not help. It asks before the first message and before each change until you switch that off, and Pause stops everything. What it may and may not do: [docs/autopilot.md](docs/autopilot.md).

## Look after it

Back up the database and the key folder together. Without the key folder, everything saved on the Integrations page has to be entered again.

The scripts do both into a dated folder under `backups/`, check them, and keep the last 14: `scripts/backup.ps1` on Windows, `scripts/backup.sh` on Linux. Restore with `scripts/restore.ps1` or `scripts/restore.sh`. Full steps: `docs/backup-restore.md`.

For a server with its own domain and https, see `docs/deployment.md` and `docker-compose.prod.yml`.

The commands below do the same by hand:

```powershell
docker compose exec -T db pg_dump -U seo -Fc -f /tmp/seo.dump seo
docker compose cp db:/tmp/seo.dump ./seo.dump
docker compose cp app:/keys ./keys-backup
```

Forgotten password:

```powershell
docker compose exec app dotnet Seo.Api.dll reset-password you@example.com "new password"
```

## Work on it

Needs the .NET 10 SDK, Node 24 with pnpm, and Docker for the database.

```powershell
docker compose up -d db
cd web; pnpm install; pnpm build
cd ../api/src/Seo.Api; dotnet run
```

The server listens on http://localhost:5080. For live interface changes, also run `pnpm dev` in `web` and open http://localhost:5173.

Tests make their own database and remove it afterwards:

```powershell
dotnet test api/tests/Seo.Tests
```

All guides are listed in `docs/README.md`: getting started, administration, architecture, security, permissions, testing and more.

| Folder | Holds |
| --- | --- |
| `web/src` | The interface |
| `web/contracts/functions.tsv` | Every function the interface calls; a test checks that the server has them all |
| `api/src/Seo.Api/Features` | One file per feature. `[Rpc("module/name")]` answers `POST /api/rpc/module/name` |
| `api/src/Seo.Api/Integrations` | The Integrations page: one class per service, with its steps and its test |
| `api/src/Seo.Api/Alerts` | Where alerts are sent |
| `api/src/Seo.Api/Jobs` | Scheduled and long-running work |
| `api/src/Seo.Api/Providers` | Outside services |
| `api/src/Seo.Api/Mcp` | Tools for AI agents, at `/mcp` |

To change the name, replace `SEO Center` in `web/src`, and the pictures in `web/src/client/assets` and `web/src/public`.
