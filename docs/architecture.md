# Architecture

SEO Center is one web server and one PostgreSQL database. The server (.NET 10) serves the React web app, answers the browser's calls under `/api`, answers AI assistants under `/mcp`, and runs its own background jobs with Hangfire. Outside services are reached through small classes in `Providers/` and `Integrations/`. This page explains the parts, the path of one request, how jobs and keys work, and how to add a function, an integration or a scheduled job.

## The parts

| Part | Where | What it does |
| --- | --- | --- |
| Web app | `web/` (React, TanStack Router and Query) | The screens. `pnpm build` runs `web/scripts/publish.mjs`, which copies the build into `api/src/Seo.Api/wwwroot`. |
| Server | `api/src/Seo.Api/` (ASP.NET Core, .NET 10) | Serves the web app, `/api/rpc/...`, `/api/auth/...`, `/mcp`, the public report and embed pages, and runs the jobs. |
| Database | PostgreSQL 17 (`postgres:17-alpine` in `docker-compose.yml`) | All data, the job queue, the cache, stored files and saved settings. |
| Jobs | Hangfire, inside the server process (`Program.cs`) | Scheduled checks, audits, rank checks, alerts, cleanups. |
| Chromium | Installed in the Docker image (`Dockerfile`), used through `Crawl/Renderer.cs` | Renders pages for audits and makes pictures of shared reports. |
| Key folder | `KeysFolder`, `/keys` in Docker (volume `seo_keys`) | Keys that protect the saved credentials. See [How keys are stored](#how-keys-are-stored). |

## Diagram

```mermaid
flowchart LR
  B["Browser"] -->|"POST /api/rpc/module/name"| R["RpcHost (Core/Core.cs)"]
  B -->|"/api/auth/..."| A["AuthEndpoints (Auth/)"]
  AI["AI assistant"] -->|"POST /mcp"| M["MCP server (Mcp/)"]
  R --> CS["CallerService: session, role, project"]
  M --> OA["OAuth: API key or token (Mcp/OAuth.cs)"]
  CS --> CTX["Ctx: user, organization, role, project"]
  OA --> CTX
  CTX --> F["Feature method (Features/, Mcp/)"]
  F --> DB[("PostgreSQL through SeoDb")]
  F --> P["Providers and Integrations"]
  P --> EXT["Outside services"]
  J["Hangfire jobs (Jobs/, [Every])"] --> F
  J --> DB
  F --> SET["SettingsStore: saved keys"]
  SET --> DB
```

## How one request travels

1. The browser sends `POST /api/rpc/{module}/{name}` with a JSON body. A request without a JSON content type gets `400 VALIDATION_ERROR` ("JSON body required"). An unknown name gets `404 NOT_FOUND`. (`Core/Core.cs`, `RpcHost.MapRpc`)
2. The name is looked up among the methods marked `[Rpc("module/name")]`. Each one has a scope (see the table below).
3. For the `Project` and `User` scopes, `CallerService.Resolve` runs (`Auth/CallerService.cs`):
   - It reads the `seo_session` cookie, hashes it and finds the session if it has not expired (30 days). No session gives `401 UNAUTHENTICATED`.
   - The caller's role comes from their `member` row in the session's active organization. If that membership no longer exists, the session switches to the user's newest organization, or creates one for a user with none. If the role still cannot be found, the call gives `403 FORBIDDEN`.
   - If the body has a `projectId`, the project must be live and visible to the caller. Owners and admins see every project of the organization; members see only the projects listed for them. Otherwise `404 NOT_FOUND`. A `Project` call without a `projectId` gives `400`.
4. `AppAddress.Remember` stores the address the person used, so scheduled mail can link back (`Core/AppAddress.cs`).
5. The body is read into the method's input record. Attributes on the record (`[Required]`, `[Range]`, `[MaxLength]` and similar) are checked by `Guard` (`Core/Core.cs`). Failures give `400` with the messages.
6. The method runs on its class (created per request by dependency injection). It receives a `Ctx` record (user id, email, organization id, role and, if used, the open project). Admin-only steps call `ctx.Require(Permissions.X)` (`Auth/Permissions.cs`).
7. The result is written as JSON (camelCase). A method may return a stream or other `IResult` instead.
8. An `AppError` becomes its status code and `{ "code", "message" }` (`ErrorMiddleware`). Any other exception is logged and answered `500 INTERNAL_ERROR`. The details stay in the log.

The three scopes, from `Core/Core.cs`:

| Scope | Sign-in | Body needs `projectId` | Example |
| --- | --- | --- | --- |
| `Scope.Project` (default) | yes | yes, a project you can open | `rank-tracking/getRankTrackingConfigs` |
| `Scope.User` | yes | no | `projects/getProjects` |
| `Scope.Public` | no | no | `stripe-projects/getStripeProjectsLoginAccount` |

`/mcp` does not use this path. Its own checks are in `Mcp/OAuth.cs` and `Mcp/Server.cs`. See [api.md](api.md).

## How jobs run

- Hangfire keeps its jobs in the same PostgreSQL database as the app (`Program.cs`, `UsePostgreSqlStorage`). The job server runs in the same process as the web server (`AddHangfireServer`). There is no separate worker.
- Recurring jobs are listed in `Jobs/RecurringJobs.cs`. Times are cron expressions in UTC, except the search alerts, which run at 00:01 in `America/Los_Angeles`.
- A public method with no arguments marked `[Every("cron")]` on a registered class is added as a recurring job at start-up (`Core/Registration.cs`, `AddMarkedJobs`).
- One-off work is queued with `IBackgroundJobClient.Enqueue`, for example audits, rank checks and alert delivery.
- Retries are set per method with `[AutomaticRetry]`. Most long jobs use `Attempts = 0`. Alert delivery retries 3 times, after 30 seconds, 5 minutes and 30 minutes, then the job is deleted (`Alerts/AlertSender.cs`).
- A job whose server died is handed out again after 5 minutes (`Jobs:LostAfterSeconds`, `Program.cs`). A running job keeps renewing its claim.
- `Jobs/JobGuard.cs` makes sure one item (one website check, one rank check) is never worked on twice at once, with a PostgreSQL advisory lock on its own connection, and gives up a job that was started 5 times.
- `Jobs/StuckJobs.cs` looks every 5 minutes for work that says it is running although no job is left for it, and marks it failed. Failed Hangfire records are removed after 30 days. `Features/SystemHealth.cs` shows both to administrators.
- `[DisableConcurrentExecution]` stops two runs of the same job at once (used by the site monitor and the weekly report).

## How keys are stored

- A key is typed on the Integrations page. The server tests it first and saves it only if the test passes (unless "save anyway" is used). See `Integrations/IntegrationsPage.cs`.
- Saved values go to the `app_settings` table. Each value is sealed with ASP.NET Data Protection (`Core/Storage.cs`, class `Secrets`). The table also keeps a hint: the last four characters of a secret, shown on the page.
- The sealing keys are files in the key folder (`KeysFolder`, default `keys` beside the app; `/keys` in Docker). If that folder is lost, saved values cannot be read. The page then asks for the value again. Back the key folder up with the database.
- `SavedConfiguration` (`Integrations/SettingsStore.cs`) puts saved values over those from `.env` and `appsettings.json`, so the rest of the code keeps reading `IConfiguration`. A change takes effect at once, with no restart. An empty saved value switches a `.env` key off.
- Other secrets: passwords are hashed (ASP.NET `PasswordHasher`, table `account`). Session tokens, API keys and OAuth tokens are stored as SHA-256 hashes. Google account tokens (table `account`) and analytics keys (`analytics_key_connections`) are sealed with `Secrets`.

## How outside services plug in

There are two kinds of outside code:

- **Integrations** (`Integrations/`). A class that implements `IIntegration` appears on the Integrations page by itself (`IntegrationsPage` finds every such class by reflection). `Info` describes it: id, name, group, steps, the fields to fill in, cost. `Test(values, stop)` makes one free request and returns a `Check` (good or bad, with a plain-words fix). Each field's `Key` is the configuration key the rest of the code reads, such as `Discord:WebhookUrl`. A field's `Pattern` is checked on the server as well as in the browser.
- **Providers** (`Providers/`). Clients that the features call: DataForSEO, Google, Bing, OpenRouter, the analytics tools and others. They fetch fixed service addresses through `IHttpClientFactory`; each client has its own time limit (see `Program.cs`). An address a person types (for example a website) must go through `Crawl/PublicWeb.cs`, which refuses private addresses unless `Crawler:AllowPrivateHosts` is set.
- **Alert channels**. A class that implements `IChannel` (`Alerts/Channel.cs`) can carry alerts. The list of channels is in `Alerts/AlertSender.cs` (`Channels`). A new channel must be added to that list.

## Folder map

| Folder | Holds |
| --- | --- |
| `api/src/Seo.Api/Auth` | Sign-in, sessions, organizations, invitations, API keys, permissions |
| `api/src/Seo.Api/Core` | `Ctx`, `[Rpc]`, errors, JSON, mail, cache, file store, secrets, registration |
| `api/src/Seo.Api/Crawl` | Fetching and reading pages, safe fetching (`Crawl/PublicWeb.cs`), the browser renderer |
| `api/src/Seo.Api/Data` | `SeoDb` (EF Core context), entities, `SchemaInstaller` |
| `api/src/Seo.Api/Features` | One file per feature area. Each `[Rpc]` method is an `/api/rpc` function |
| `api/src/Seo.Api/Integrations` | One class per outside service on the Integrations page |
| `api/src/Seo.Api/Alerts` | Alert rules, delivery and the channels |
| `api/src/Seo.Api/Jobs` | Hangfire jobs and the recurring job list |
| `api/src/Seo.Api/Providers` | Clients for outside data services |
| `api/src/Seo.Api/Mcp` | The `/mcp` server and its tools, OAuth for AI clients |
| `api/src/Seo.Api/Resources` | `schema.sql`, `extra.sql`, `sql/*.sql`, `skills/`, `mcp-tools.json`, report format |
| `api/src/Seo.Api/Assets` | `Assets/widget.html`, the page shown by AI clients that can show widgets |
| `api/tests/Seo.Tests` | The tests. See [testing.md](testing.md) |
| `web/src/api` | Typed calls to the server, one file per area, using `fn` from `fn.ts` |
| `web/src/client` | Components, features and shared code |
| `web/src/routes` | Pages, by file name (TanStack Router) |
| `web/contracts/functions.tsv` | The list of the original functions, with their scope. A test checks it |
| `scripts/` | Backup and restore scripts for Windows and Linux |
| `caddy/` | The Caddy configuration for the production compose file |

## How to add a function

1. **Server.** In a class in `api/src/Seo.Api/Features` (or the right area folder) add a public method:

   ```csharp
   public record NoteInput([Required, MaxLength(500)] string Text);

   [Rpc("notes/save")]
   public async Task<object> Save(Ctx ctx, NoteInput input) { ... }
   ```

   The first parameter is `Ctx`, then the input record if any, then optionally `CancellationToken`. Pick the scope with `Scope.User` or `Scope.Public` when no project is needed. Admin-only steps call `ctx.Require(Permissions.X)`. A project function must use only `ctx.Project`. Classes that contain `[Rpc]` methods are registered automatically (`RpcHost.AddRpc`).
2. **Browser.** In `web/src/api/<area>.ts` add a typed call:

   ```ts
   export const saveNote = fn<{ projectId: string; text: string }, { id: string }>("notes/save");
   ```

   Do not add the new name to `web/contracts/functions.tsv`. `CoverageTests` asserts that file has exactly 208 lines.
3. **Test.** Add a test in `api/tests/Seo.Tests` (see [testing.md](testing.md)).
4. **Check.** Run `dotnet test api/tests/Seo.Tests` and `pnpm typecheck` in `web/`.

## How to add an integration

1. Add a class in `api/src/Seo.Api/Integrations` that implements `IIntegration`. Set `Info` (id, name, group, order, summary, what it unlocks, cost and its note, steps, fields). Add `IChannel` too if it sends alerts.
2. Read the key through `IConfiguration` under the field key, so saved values are picked up.
3. Write `Test`. Make one request that costs nothing and changes nothing. Return `Check.Good(...)` or `Check.Bad(message, fix)` in plain words.
4. No registration line is needed. The class is created with `ActivatorUtilities`, so its constructor parameters must be services that are registered.
5. `IntegrationTests` checks that every integration is complete. Run it.
6. The web page is built from `Info`. No web change is needed.

## How to add a scheduled job

1. Put a public, parameterless method marked `[Every("cron")]` on a class. Cron times are UTC.
2. Make sure the class is registered: mark it `[Service]` (`Core/Registration.cs`) or add it in `Program.cs`. Some job classes use the mark (for example `Jobs/SearchConsoleRanks.cs`); others are added in `Program.cs`.
3. Make the method safe to run again, and set `[AutomaticRetry(Attempts = n)]` if it may be retried.
4. For a one-off run, inject `IBackgroundJobClient` and call `Enqueue`.
5. Add a test for the work, not for the timer.
