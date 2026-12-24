# Testing

The server has 140 test methods in 24 files under `api/tests/Seo.Tests`. They run the real app on a real PostgreSQL database, with outside services replaced by fakes that run inside the test process. The web app has no unit tests; it is checked by its type checker and build. This page explains how to run the tests, what they cover and what they do not, how to add one, and what to check before a release.

## Running the tests

You need the .NET 10 SDK, Node 24 with pnpm, and Docker for the database.

1. Start the database. The compose file publishes it on `127.0.0.1:5434`:

   ```powershell
   docker compose up -d db
   ```

2. Run all server tests:

   ```powershell
   dotnet test api/tests/Seo.Tests
   ```

3. Run one class (the filter matches the class name):

   ```powershell
   dotnet test api/tests/Seo.Tests --filter "FullyQualifiedName~IntegrationTests"
   ```

4. Check the web app:

   ```powershell
   cd web
   pnpm install
   pnpm typecheck
   pnpm build
   ```

The tests connect to `localhost:5434` as user `seo` with the password `seo_local_dev` (the fixture in `App.cs`, the same as the compose default). Each test class creates its own database named `seo_unit_` followed by eight random characters, and drops it afterwards. Tests run one at a time (`DisableTestParallelization` in `App.cs`), because the job system keeps its storage in a static.

In CI (`.github/workflows/ci.yml`), the server job starts a `postgres:17-alpine` service on port 5434 and runs `dotnet test api/tests/Seo.Tests`. A second job runs `pnpm typecheck` and `pnpm build`. A third job checks `docker-compose.prod.yml`, builds the image, and does nothing more.

## What the tests cover

The fixture (`App.cs`) starts the app on an empty database, signs up an owner, and creates a project called "Acme" with the domain `acme.test`. Test classes use the app through `app.Call(function, input)` and `app.Try(function, input)`.

| File | What it checks, in plain words |
| --- | --- |
| `AuthFlowTests.cs` | A reset link works once and signs out every session; unknown addresses look the same; changing the password needs the old one and signs other devices out; Google sign-in lets in only verified, known or invited people; a Google-only account sets a password after a recent sign-in; only the signed-in owner can confirm an email; the last owner cannot leave a team |
| `AiModelTests.cs` | Old OpenRouter keys still work; the sample mode stays sample; streamed tool calls, with and without schema support; the connection test's messages |
| `AiAppTests.cs` | An outside AI app asks for access, the person agrees, the app reads its tools and renews its pass, and the person takes the access back; wrong or changed requests are refused |
| `AlertsTests.cs` | A site must be down twice before an alert; recovery is announced once; domain end dates; warnings come once per limit; channels connect and alerts reach them |
| `AuditFlowTests.cs` | A whole website check of a small site with planted faults: each one is reported on the right page and none on healthy pages; an AI visibility run to its end; ranking trend and grid with real positions; a reply stopped half way |
| `Audit1Tests.cs`, `Audit2Tests.cs` | Every function called with made-up numbers and again without any key; the result is [feature-status.md](feature-status.md) |
| `BingTests.cs` | Links, searches and IndexNow work, and the key stays out of logs; odd files, dates and looks |
| `ConnectionTests.cs` | The weekly report is mailed once to the people who asked; Google connects, reports and disconnects; tools with a key connect; alerts wait for a second bad day |
| `CoverageTests.cs` | Every function in `web/contracts/functions.tsv` exists with the same scope; every function the web API files call exists; spend is reported by day, feature and project; skills can be downloaded; Shopify signatures are checked against the domain; a streamed answer is put together |
| `DomainProfileTests.cs` | Refusals are plain sentences; Open PageRank asks once for all sites; one broken source does not break the page; DNS, registry and archive answers are read |
| `EasyTests.cs` | The last address used is remembered for scheduled mail; the getting-started list can be dismissed |
| `IntegrationTests.cs` | A saved key works at once and never comes back to the browser; unknown fields are refused; every integration is complete |
| `JobsTests.cs` | Lost jobs go on without paying twice; one item never runs twice at once; stuck work is marked failed; deleted items stop quietly; System health and Try again, for administrators only |
| `KeywordIdeasTests.cs` | Bangla seeds; phrases grouped by whole words; keyword planner files in UTF-16; answers kept and a refusing source is left alone |
| `QuickConnectTests.cs` | A pasted key is recognized, asked about when it fits several services, tested and saved; the OpenRouter sign-in |
| `RanksTests.cs` | Changes compare weighted averages; missing days stay empty; keywords become exact expressions within the size limit; position history and live checks |
| `SecurityTests.cs` | Browser protection headers, requests from other sites, size and rate limits, private addresses closed to the page reader, no default database password on a public address |
| `SpeedTests.cs` | Lighthouse insights are read; visitor numbers are rated and gaps kept; a key is tested, saved, and a page is tested |
| `TenantTests.cs` | Every function and AI tool called as a stranger and as a limited member: nothing leaks and nothing changes; what each role may do |
| `ToolsMakerTests.cs` | Pictures listed with size, format and missing description; comparing pages shows the terms you miss; Bangla words stay whole |
| `ToolsPageTests.cs` | The page tools read a real page; a page hidden from Google does not score well; picture sizes; versions and headers; private addresses refused |
| `ToolsSiteTests.cs` | robots.txt groups; sitemaps read packed or not, bad ones explained; schema; language tags; per-person limits; llms.txt draft |
| `WebTests.cs` | Pages become markdown without menus, scripts or hidden text; a very deep page does not overflow; map answers read and unsafe links dropped; Tavily and Exa answers; map from OpenStreetMap without a Google key; the assistant reads pages |

The outside services are fakes: `app.Google` plays Google, `app.Mail` receives mail, and a small local server answers for PostHog, Umami and Plausible (`app.Tools` sets the answers). No test calls the internet. Private addresses are allowed in tests only through `Crawler:AllowPrivateHosts`.

## What the tests do not cover

- The real services. Google, DataForSEO, the AI providers, Bing, SerpApi, Telegram and the others are faked. A test that passes says the code reads their answers as written in the fake, not that the real service answers the same way. The Integrations page's "Test" button is the check for the real service.
- The web interface. There are no browser or component tests. The type checker and the build catch broken code, not broken layouts. Check the screens by hand (see the checklist).
- Docker. CI builds the image and checks the compose file. It does not start the containers, make a backup or restore one. [backup-restore.md](backup-restore.md) has the drill for that.
- Load. The tests use a small set of data. For the website check a test really kills the server in the middle; for the other jobs the tests imitate it.
- The backup and restore scripts in `scripts/`.

## The function table

The table of functions in [api.md](api.md#functions-on-apirpc) is generated from the code, not typed by hand. After a change to a `[Rpc]` function, to `web/contracts/functions.tsv` or to `web/src/api/*.ts`, run this from the repository root and commit the result:

```powershell
node scripts/api-table.mjs --write
```

Without `--write` it prints the table only. The script also prints `missing on server:` to the console. That list must be empty: it names any function the web app calls that the server does not have.

## Adding a test

1. Add a file `api/tests/Seo.Tests/<Topic>Tests.cs` in the namespace `Seo.Tests`, or add to an existing file that matches the topic.
2. Take the `App` fixture:

   ```csharp
   public class NoteTests(App app) : IClassFixture<App>
   {
       [Fact]
       public async Task The_integrations_list_is_not_empty()
       {
           var answer = await app.Call("integrations/list");
           Assert.NotEmpty(answer["items"]!.AsArray());
       }
   }
   ```

   Use `app.Try(function, input)` when the test expects an error: it returns the status and the body without throwing.
3. Use the fakes for outside services. Do not add a real address.
4. A new behaviour needs a test that fails without the change.

## Before a release

Run these, and note in the release what you saw:

1. `dotnet test api/tests/Seo.Tests` passes, and `pnpm typecheck` and `pnpm build` pass in `web/`. CI is green.
2. Start from an empty database (`docker compose down -v` on a test machine, then `docker compose up -d --build`). Open `http://localhost:8080/api/health`; it must say `{"status":"ok"}`.
3. Sign up the first account. Sign up a second address without an invitation; it must be refused.
4. Create a project. Run a site audit on a small site (a handful of pages). The results and the issues list load.
5. On Integrations, press Test on each connected service. Each card shows a result and a time.
6. On the Monitor page, send a test alert on each connected channel. Each one arrives.
7. Connect an AI client with an API key, and call `whoami` (see [api.md](api.md#example-2-call-the-mcp-server-with-an-api-key)).
8. Check the page at 360 px wide and in dark mode, and that every control works with the keyboard.
9. Back up and restore on a second machine, as in [backup-restore.md](backup-restore.md).
