# API

SEO Center has three ways in. The web app uses `/api/rpc/...` with a sign-in cookie. Sign-in, sign-out, invitations, team keys and API keys use `/api/auth/...`. AI assistants use `/mcp` with an API key or an OAuth connection. This page explains each one, the error codes, the limits, two worked examples for `localhost`, and the list of every function on `/api/rpc`.

The examples use `http://localhost:8080`, the address of the Docker setup. With `dotnet run` the server listens on `http://localhost:5080` instead (`appsettings.json`).

## Health

`GET /api/health` returns `{"status":"ok"}` when the server answers. The Docker health check calls it every 30 seconds.

## Browser calls: `/api/rpc/{module}/{name}`

- Method `POST`, body is JSON, `Content-Type: application/json`. Any other content type is refused with `400 VALIDATION_ERROR`.
- The response is JSON. On an error the body is `{ "code": "...", "message": "..." }`. The browser shows the code, and uses `INTERNAL_ERROR` when the code is not in capitals (`web/src/client/lib/rpc.ts`).
- Sign-in is a cookie called `seo_session`: HTTP-only, `SameSite=Lax`, `Secure` when the address is https, valid 30 days.
- A function with scope `Project` needs `"projectId"` in the body, for a project the caller can open. See the scopes in [architecture.md](architecture.md#how-one-request-travels).
- API keys do not work on `/api/rpc`. They work on `/mcp` only.

## Sign-in, sign-up and sessions: `/api/auth/...`

| Method and path | Body | Result |
| --- | --- | --- |
| `GET /api/sign-up-status` | none | `{ "firstAccount": true or false, "chatGptSignIn": false }`. `firstAccount` is true only while no user exists |
| `POST /api/auth/sign-up/email` | `{ "email", "password", "name"? }` | Creates the account. Refused unless it is the first account or the email has a pending invitation. Password 8 to 128 characters. Does not sign in |
| `POST /api/auth/sign-in/email` | `{ "email", "password" }` | Sets the `seo_session` cookie. Returns `{ "redirect", "token", "user" }` |
| `POST /api/auth/request-password-reset` | `{ "email" }` | Emails a one-time reset link, valid for one hour. Always answers `{ "status": true }`, so it does not show whether an address has an account. Needs email connected |
| `POST /api/auth/reset-password` | `{ "token", "newPassword" }` | Sets the new password from the emailed link. Signs out every device. A used, expired or wrong link gives `INVALID_TOKEN` |
| `POST /api/auth/send-verification-email` | none | Emails a link that confirms the signed-in address (valid one day). Needs email connected |
| `GET /api/auth/verify-email?token=...` | none (opened in the browser) | Confirms the address. Works only in the browser where the person is signed in. Redirects to `/settings` or to `/auth-error` |
| `POST /api/auth/change-password` | `{ "currentPassword"?, "newPassword" }` | Changes the password and signs out the other devices. The current password is needed when one exists. Without a password, a sign-in within the last ten minutes is needed |
| `GET /api/auth/security` | none | The person's email and whether it is confirmed, whether a password and Google are set, whether email and Google are ready, and the signed-in devices |
| `POST /api/auth/revoke-other-sessions` | none | Signs out every device except this one |
| `POST /api/auth/sign-in/social` | `{ "provider": "google", "callbackURL"? }` | Returns `{ "url", "redirect": true }`. The browser goes to that Google address. `PROVIDER_NOT_FOUND` until Google sign-in is saved |
| `GET /api/auth/callback/google` | none (opened by Google) | Signs in, or links Google to the signed-in account. Failures redirect to `/auth-error?error=...` |
| `POST /api/v1/integrations/provision`, `/connection/pause`, `/connection/resume`, `/sso/launch` | signed by Chithii's server | Connects a Chithii project to a team and opens it. See [chithii.md](chithii.md) |
| `GET /chithii/open?code=...` | a single-use code | Signs in somebody who opened SEO Center from Chithii. See [chithii.md](chithii.md) |
| `GET` and `POST /chithii/connect` | form field `password` | Connects an existing account to the person who came from Chithii, after its password is typed once |
| `POST /api/auth/sign-out` | none | Ends the session and clears the cookie |
| `GET /api/auth/get-session` | none | `{ "session", "user" }`, or `null` when not signed in |
| `POST /api/auth/update-user` | `{ "name"?, "analyticsOptedOut"? }` | Updates the person's own details |
| `GET /api/auth/organization/get-invitation?id=...` | none | The invitation, for the signed-in address it names |
| `POST /api/auth/organization/accept-invitation` | `{ "invitationId" }` | Joins the organization |
| `POST /api/auth/organization/reject-invitation` | `{ "invitationId" }` | Declines it |
| `POST /api/auth/organization/cancel-invitation` | `{ "invitationId" }` | Cancels a pending invitation (needs the cancel permission) |
| `POST /api/auth/organization/remove-member` | `{ "memberIdOrEmail", "organizationId"? }` | Removes a member (needs the remove permission) |
| `POST /api/auth/organization/update` | `{ "data", "organizationId"? }` | Changes the organization's name (needs the update permission) |
| `POST /api/auth/api-key/create` | `{ "name"?, "expiresIn"? }` | Creates an API key. `expiresIn` is in seconds. The key is shown once |
| `GET /api/auth/api-key/list` | none | The signed-in person's keys, without the key itself |
| `POST /api/auth/api-key/delete` | `{ "keyId" }` | Deletes one of the person's keys |

These paths answer `400 EMAIL_NOT_CONFIGURED` while email is not connected: `/api/auth/request-password-reset` and `/api/auth/send-verification-email`. To reset a password without email, see [admin-guide.md](admin-guide.md#reset-a-password).

The sign-in and sign-up paths share a limit of 10 requests a minute from one address. More than that gets `429` with no body.

## API keys and the MCP server: `/mcp`

An AI client connects to `https://your-address/mcp` and uses one of two ways to prove who it is:

- **API key.** Create it under `POST /api/auth/api-key/create`, or on the Settings page. The key starts with `oseo_`. Send it either as `Authorization: Bearer oseo_...` or as an `x-api-key` header. The server stores only a SHA-256 hash, so a lost key cannot be shown again; make a new one. A key works in the organization it was made in, until it expires or is deleted.
- **OAuth.** Clients that support it register at `POST /api/auth/oauth2/register`, send the person to `GET /api/auth/oauth2/authorize`, and exchange the code at `POST /api/auth/oauth2/token`. The person approves through `POST /api/oauth/consent`. Codes last 10 minutes, access tokens 24 hours, refresh tokens 30 days. Discovery documents are at `/.well-known/oauth-authorization-server` and `/.well-known/oauth-protected-resource/mcp`.

Every request checks the person's role again. A person who leaves the organization loses access at once (`account_access_revoked`).

Rules of the endpoint:

- `POST` only. Other methods get `405`.
- A browser origin must be the server's own address (or a loopback address). Others get `403 invalid_origin`.
- Each request stands alone: there is no open stream.
- MCP responses use the standard MCP JSON-RPC format. The server name is `seo`, version `1.0.0`.
- The server lists 108 tool names, two of which are display tools that only widget-capable clients see. Tools that fetch fresh data use credits. One credit is $0.001 of provider cost, and the server tells the assistant to ask before a large run.

## Errors

The code is what the browser reads. The status is the HTTP status.

| Code | Status | Meaning |
| --- | --- | --- |
| `UNAUTHENTICATED` | 401 | No valid sign-in on `/api/rpc` |
| `UNAUTHORIZED` | 401 | No valid sign-in on `/api/auth` (a different code from `UNAUTHENTICATED`) |
| `FORBIDDEN` | 403 | The role does not allow the action |
| `NOT_FOUND` | 404 | Missing, or not a project you can open. Also used for the paid-plan functions, which this install does not have |
| `CONFLICT`, `AUDIT_ALREADY_RUNNING` | 409 | The change clashes with the current state |
| `VALIDATION_ERROR`, `UNKNOWN_LOCATION`, `AI_VISIBILITY_ERROR` | 400 | The input is wrong. `message` says what |
| `INSUFFICIENT_CREDITS` | 402 | The AI helper's provider account is out of credit. `PAYMENT_REQUIRED` is mapped the same way but nothing in the code read for this page raises it |
| `RATE_LIMITED` | 429 | Too many requests. Wait and try again |
| `UPSTREAM_UNAVAILABLE`, `DATAFORSEO_AUTH_FAILED` | 502 | An outside service did not answer or refused the key |
| A code that starts with a small letter, such as `gsc_reconnect_required` | 424 | An outside service said no in a way the user must act on |
| Auth codes such as `INVALID_EMAIL_OR_PASSWORD` (401), `PASSWORD_TOO_SHORT` (400), `INVALID_PASSWORD` (400), `INVALID_TOKEN` (400), `USER_ALREADY_EXISTS_USE_ANOTHER_EMAIL` (422), `INVITATION_NOT_FOUND` (400), `KEY_NOT_FOUND` (404), `EMAIL_NOT_CONFIGURED` (400), `PROVIDER_NOT_FOUND` (400) | as shown | Sign-up, sign-in, invitations and keys |
| `INTERNAL_ERROR` | 500 | Something unexpected. The details are in the server log, not in the response |

A `429` from the rate limiter has no body. A `401` on `/mcp` sends a `WWW-Authenticate` header that points to the protected-resource document.

## Limits

| What | Limit | Where |
| --- | --- | --- |
| Sign-in and sign-up attempts | 10 a minute from one address | `Program.cs` (`credentials`) |
| Public embed views | 120 a minute per embed link | `Program.cs` (`embeds`) |
| OAuth client registration body | 64,000 bytes | `Mcp/OAuth.cs` |
| Invitations waiting at once | 20 per organization | `Features/Team.cs` |
| Invitation lifetime | 7 days | `Features/Team.cs` |
| Session lifetime | 30 days | `Auth/CallerService.cs` |
| Password length | 8 to 128 characters | `Auth/AuthEndpoints.cs` |
| Saved integration value | 20,000 characters | `Integrations/IntegrationsPage.cs` |
| Site audit pages per run | 10 to 10,000 (default 50) | `Features/SiteAudit.cs` |
| Start address of an audit | 2,048 characters | `Features/SiteAudit.cs` |
| Keywords per add call (rank tracking) | 5,000 | `Features/RankTracking.cs` |
| Keywords in the free rankings | 500 | `Features/FreeRanks.cs` |
| Report templates per project | 10 | `Features/Reports.cs` |
| Report size | 500,000 characters; 10,000 reports per project; 5 GB per workspace (organization) | `Features/Reports.cs` |
| Page read by the page tools | 5 MB of HTML, 10 redirects | `Features/Tools/PageFetch.cs` |
| Links checked by the link tool | 200 | `Features/Tools/LinkCheck.cs` |
| Sitemap | 50,000 addresses per file, 20 files, 10 MB download | `Features/Tools/SitemapTool.cs` |

## Example 1: sign in and list projects

Create the first account through the web app, or with `POST /api/auth/sign-up/email` on a new install. Then:

```sh
curl -s -c cookies.txt -H "Content-Type: application/json" \
  -d '{"email":"you@example.com","password":"your password"}' \
  http://localhost:8080/api/auth/sign-in/email

curl -s -b cookies.txt -H "Content-Type: application/json" \
  -d '{}' \
  http://localhost:8080/api/rpc/projects/getProjects
```

The first call saves the session cookie to `cookies.txt`. The second sends it back and gets the projects you can open. `projects/getProjects` has scope `User`, so it needs no `projectId`. For a project function, add `"projectId":"..."` with an id from that answer.

## Example 2: call the MCP server with an API key

Create a key first (Settings, or `POST /api/auth/api-key/create` with a signed-in cookie), and put it in place of `oseo_PASTE_YOUR_KEY`:

```sh
curl -s -X POST http://localhost:8080/mcp \
  -H "Authorization: Bearer oseo_PASTE_YOUR_KEY" \
  -H "Accept: application/json, text/event-stream" \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"whoami","arguments":{}}}'
```

`whoami` returns the email, organization id and role of the key's owner. To see every tool, send `"method":"tools/list"` instead. These two examples were written from the code and were not run against a live server.

## Functions on `/api/rpc`

Every function the web app or the contract file uses, generated from `web/contracts/functions.tsv`, `web/src/api/*.ts` and the `[Rpc]` attributes in `api/src/Seo.Api`. "Defined in" is the server file. "Contract" means the function is listed in `web/contracts/functions.tsv`, which a test checks. "Web file" is the module in `web/src/api` that calls it.

<!-- functions:start -->

Total: 269 functions (208 in the contract file, the rest used by the web app or defined on the server).

### account-deletion

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `account-deletion/getAccountDeletionStatus` | Signed in, no project | Features/Hosted.cs | yes | account.ts |
| `account-deletion/requestAccountDeletion` | Signed in, no project | Features/Hosted.cs | yes | account.ts |

### agent

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `agent/getAgentAccess` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/getChatHistory` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/getChatUpdates` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/getSuggestedQuestion` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/rateAgentReply` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/sendMessage` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |
| `agent/stopReply` | Needs a `projectId` you can open | Features/Agent.cs | yes | - |

### ai-search

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `ai-search/explorePrompt` | Needs a `projectId` you can open | Features/PromptExplorer.cs | yes | - |

### ai-visibility

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `ai-visibility/estimateAiVisibilityCost` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/exportAiVisibilityData` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/generateAiVisibilityPrompts` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |
| `ai-visibility/getAiResearchSetup` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |
| `ai-visibility/getAiVisibilityAnswer` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/getAiVisibilityResults` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/getAiVisibilityRun` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/getAiVisibilitySources` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/getAiVisibilityTracker` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/getAiVisibilityTrend` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/getAiVisibilityTrendBreakdown` | Needs a `projectId` you can open | Features/AiVisibilityResults.cs | yes | - |
| `ai-visibility/listAiResearchKeywords` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |
| `ai-visibility/researchAiVisibilityPrompts` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |
| `ai-visibility/runAiVisibilityCheck` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/saveAiVisibilityTracker` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/setAiVisibilitySchedule` | Needs a `projectId` you can open | Features/AiVisibility.cs | yes | - |
| `ai-visibility/startAiResearchSetup` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |
| `ai-visibility/updateAiResearchKeywords` | Needs a `projectId` you can open | Features/AiResearch.cs | yes | - |

### alerts

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `alerts/get` | Needs a `projectId` you can open | Alerts/AlertSettings.cs | no | alerts.ts |
| `alerts/set` | Needs a `projectId` you can open | Alerts/AlertSettings.cs | no | alerts.ts |
| `alerts/test` | Needs a `projectId` you can open | Alerts/AlertSettings.cs | no | alerts.ts |

### analytics

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `analytics/getAnalyticsDashboardReport` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `analytics/getProjectAnalyticsSources` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `analytics/setActiveAnalyticsProvider` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |

### audit

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `audit/deleteAudit` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditCapabilities` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditHistory` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditIssues` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditPages` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditSchedule` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditStatus` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getAuditSummary` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/getCrawlProgress` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/saveAuditSchedule` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |
| `audit/startAudit` | Needs a `projectId` you can open | Features/SiteAudit.cs | yes | - |

### backlinks

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `backlinks/getBacklinksOverview` | Needs a `projectId` you can open | Features/Backlinks.cs | yes | - |
| `backlinks/getBacklinksReferringDomains` | Needs a `projectId` you can open | Features/Backlinks.cs | yes | - |
| `backlinks/getBacklinksRows` | Needs a `projectId` you can open | Features/Backlinks.cs | yes | - |
| `backlinks/getBacklinksTopPages` | Needs a `projectId` you can open | Features/Backlinks.cs | yes | - |

### billing

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `billing/createBillingPortalSession` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/createPlanCheckout` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/createTopUpCheckout` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/getBillingAccount` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/getBillingUsage` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/listBillingInvoices` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/previewPlanUpgrade` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/reportCheckoutStart` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/setAutoReload` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/setInvoiceEmails` | Signed in, no project | Features/Hosted.cs | yes | - |
| `billing/upgradePlan` | Signed in, no project | Features/Hosted.cs | yes | - |

### bing

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `bing/getLinks` | Needs a `projectId` you can open | Features/BingData.cs | no | bing.ts |
| `bing/getSearches` | Needs a `projectId` you can open | Features/BingData.cs | no | bing.ts |
| `bing/importLinks` | Needs a `projectId` you can open | Features/BingData.cs | no | bing.ts |
| `bing/refreshLinks` | Needs a `projectId` you can open | Features/BingData.cs | no | bing.ts |

### config

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `config/getSeoApiKeyStatus` | Signed in, no project | Features/Settings.cs | yes | - |

### crawlerAccess

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `crawlerAccess/deleteCrawlerCredential` | Signed in, no project | Features/CrawlerCredentials.cs | yes | - |
| `crawlerAccess/listCrawlerCredentials` | Signed in, no project | Features/CrawlerCredentials.cs | yes | - |
| `crawlerAccess/saveCrawlerCredential` | Needs a `projectId` you can open | Features/CrawlerCredentials.cs | yes | - |

### currency

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `currency/getCurrency` | Signed in, no project | Features/Settings.cs | yes | - |
| `currency/setCurrency` | Signed in, no project | Features/Settings.cs | yes | - |

### dashboard

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `dashboard/dismissDashboardAgentCard` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/dismissDashboardAnalyticsCard` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardActivation` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardBacklinks` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardEmergingQueries` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardKeywords` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardLinkActivity` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/getDashboardOverview` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |
| `dashboard/setDashboardStepDismissed` | Needs a `projectId` you can open | Features/Dashboard.cs | yes | - |

### distance-unit

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `distance-unit/getDistanceUnit` | Signed in, no project | Features/Settings.cs | yes | - |
| `distance-unit/setDistanceUnit` | Signed in, no project | Features/Settings.cs | yes | - |

### domain

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `domain/getDomainKeywordsPage` | Needs a `projectId` you can open | Features/DomainResearch.cs | yes | - |
| `domain/getDomainKeywordSuggestions` | Needs a `projectId` you can open | Features/DomainResearch.cs | yes | - |
| `domain/getDomainOverview` | Needs a `projectId` you can open | Features/DomainResearch.cs | yes | - |
| `domain/getDomainPagesPage` | Needs a `projectId` you can open | Features/DomainResearch.cs | yes | - |

### domainProfile

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `domainProfile/check` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/dns` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/firstSeen` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/pageRank` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/popularity` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/registration` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/start` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/subdomains` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |
| `domainProfile/technology` | Needs a `projectId` you can open | Features/DomainProfile.cs | no | domainProfile.ts |

### embeds

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `embeds/getEmbedLink` | Needs a `projectId` you can open | Features/Embeds.cs | yes | - |
| `embeds/setEmbedLink` | Needs a `projectId` you can open | Features/Embeds.cs | yes | - |

### everyApp

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `everyApp/getEveryAppAccount` | Signed in, no project | Features/Hosted.cs | yes | - |

### freeRanks

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `freeRanks/add` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/checkLive` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/get` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/history` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/refresh` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/remove` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/setPlace` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |
| `freeRanks/suggestions` | Needs a `projectId` you can open | Features/FreeRanks.cs | no | freeRanks.ts |

### ga4

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `ga4/disconnectGa4` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `ga4/getGa4Connection` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `ga4/listGa4Properties` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `ga4/setGa4Property` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `ga4/startGa4Link` | Signed in, no project | Features/GoogleConnections.cs | yes | - |

### google-maps

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `google-maps/getLocalMapCopyright` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `google-maps/getMapSource` | Needs a `projectId` you can open | Features/LocalSeo.cs | no | localSeo.ts |

### googleAccounts

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `googleAccounts/getGoogleAccountRemovalImpact` | Signed in, no project | Features/GoogleConnections.cs | yes | - |
| `googleAccounts/removeGoogleAccount` | Signed in, no project | Features/GoogleConnections.cs | yes | - |

### gsc

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `gsc/disconnectGsc` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `gsc/getGscConnection` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `gsc/getGscGrantStatus` | Signed in, no project | Features/GoogleConnections.cs | yes | - |
| `gsc/listGscSites` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `gsc/setGscSite` | Needs a `projectId` you can open | Features/GoogleConnections.cs | yes | - |
| `gsc/startGscLink` | Signed in, no project | Features/GoogleConnections.cs | yes | - |

### indexnow

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `indexnow/checkIndexNowKeyFiles` | Needs a `projectId` you can open | Features/IndexNow.cs | yes | - |
| `indexnow/getIndexNowHistory` | Needs a `projectId` you can open | Features/IndexNow.cs | no | bing.ts |
| `indexnow/getIndexNowSetup` | Needs a `projectId` you can open | Features/IndexNow.cs | yes | - |
| `indexnow/setUpIndexNow` | Needs a `projectId` you can open | Features/IndexNow.cs | yes | - |
| `indexnow/submitIndexNowUrls` | Needs a `projectId` you can open | Features/IndexNow.cs | yes | - |

### integrations

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `integrations/list` | Signed in, no project | Integrations/IntegrationsPage.cs | no | integrations.ts |
| `integrations/openrouter` | Signed in, no project | Integrations/QuickConnect.cs | no | integrations.ts |
| `integrations/quick` | Signed in, no project | Integrations/QuickConnect.cs | no | integrations.ts |
| `integrations/remove` | Signed in, no project | Integrations/IntegrationsPage.cs | no | integrations.ts |
| `integrations/save` | Signed in, no project | Integrations/IntegrationsPage.cs | no | integrations.ts |
| `integrations/speedSignIn` | Signed in, no project | Integrations/QuickConnect.cs | no | integrations.ts |
| `integrations/test` | Signed in, no project | Integrations/IntegrationsPage.cs | no | integrations.ts |

### keywordIdeas

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `keywordIdeas/find` | Needs a `projectId` you can open | Features/KeywordIdeas.cs | no | keywordIdeas.ts |
| `keywordIdeas/importPlanner` | Needs a `projectId` you can open | Features/KeywordIdeas.cs | no | keywordIdeas.ts |
| `keywordIdeas/wikipedia` | Needs a `projectId` you can open | Features/KeywordIdeas.cs | no | keywordIdeas.ts |

### keywords

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `keywords/deleteSavedKeywordTag` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/exportSavedKeywords` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/generateKeywordSuggestions` | Needs a `projectId` you can open | Features/KeywordSuggestions.cs | yes | - |
| `keywords/getKeywordSuggestions` | Needs a `projectId` you can open | Features/KeywordSuggestions.cs | yes | - |
| `keywords/getSavedKeywords` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/getSerpAnalysis` | Needs a `projectId` you can open | Features/Keywords.cs | yes | - |
| `keywords/refreshSavedKeywordMetrics` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/removeSavedKeywords` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/researchKeywords` | Needs a `projectId` you can open | Features/Keywords.cs | yes | - |
| `keywords/saveKeywords` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/updateSavedKeywordTag` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |
| `keywords/updateSavedKeywordTags` | Needs a `projectId` you can open | Features/SavedKeywords.cs | yes | - |

### lighthouse

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `lighthouse/exportAuditLighthouseIssues` | Needs a `projectId` you can open | Features/Lighthouse.cs | yes | - |
| `lighthouse/getAuditLighthouseIssues` | Needs a `projectId` you can open | Features/Lighthouse.cs | yes | - |

### local-seo

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `local-seo/createLocalTracker` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/deleteLocalTracker` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/getLocalScan` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/getLocalTracker` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/getScheduledLocalChecksPaused` | Signed in, no project | Features/LocalSeo.cs | yes | - |
| `local-seo/listLocalTrackers` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/lookupLocalBusiness` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/startLocalCheck` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/updateLocalKeywords` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |
| `local-seo/updateLocalSettings` | Needs a `projectId` you can open | Features/LocalSeo.cs | yes | - |

### mcp-connections

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `mcp-connections/getMcpConsentPrompt` | Signed in, no project | Mcp/OAuth.cs | yes | - |
| `mcp-connections/getMcpConsentRequest` | Signed in, no project | Mcp/OAuth.cs | yes | - |
| `mcp-connections/listMcpConnections` | Signed in, no project | Mcp/OAuth.cs | yes | - |
| `mcp-connections/revokeMcpConnection` | Signed in, no project | Mcp/OAuth.cs | yes | - |

### monitor

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `monitor/get` | Needs a `projectId` you can open | Features/Monitor.cs | no | monitor.ts |
| `monitor/setDomainExpiry` | Needs a `projectId` you can open | Features/Monitor.cs | no | monitor.ts |
| `monitor/start` | Needs a `projectId` you can open | Features/Monitor.cs | no | monitor.ts |
| `monitor/stop` | Needs a `projectId` you can open | Features/Monitor.cs | no | monitor.ts |

### nearby

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `nearby/findPlaces` | Needs a `projectId` you can open | Features/NearbyBusinesses.cs | no | localSeo.ts |
| `nearby/listNearby` | Needs a `projectId` you can open | Features/NearbyBusinesses.cs | no | localSeo.ts |

### notifications

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `notifications/getNotifications` | Signed in, no project | Features/Notifications.cs | yes | - |
| `notifications/getNotificationStatus` | Signed in, no project | Features/Notifications.cs | yes | - |
| `notifications/markNotificationsRead` | Signed in, no project | Features/Notifications.cs | yes | - |

### onboarding

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `onboarding/dismissGscNudge` | Signed in, no project | Features/Settings.cs | yes | - |
| `onboarding/dismissSidebarNotice` | Signed in, no project | Features/Settings.cs | yes | - |
| `onboarding/getOnboardingAgent` | Signed in, no project | Mcp/OAuth.cs | yes | - |
| `onboarding/getOnboardingAnswers` | Signed in, no project | Features/Settings.cs | yes | - |
| `onboarding/saveOnboardingAnswers` | Signed in, no project | Features/Settings.cs | yes | - |

### organization

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `organization/getOrganizationContext` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/getTeam` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/sendTeamInvitation` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/setMemberAccess` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/switchOrganization` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/switchToProjectOrganization` | Signed in, no project | Features/Team.cs | yes | - |
| `organization/transferOwnership` | Signed in, no project | Features/Team.cs | yes | - |

### plausible

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `plausible/connectPlausible` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `plausible/disconnectPlausible` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `plausible/getPlausibleConnection` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |

### posthog

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `posthog/connectPosthog` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `posthog/disconnectPosthog` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `posthog/getPosthogConnection` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `posthog/listPosthogProjects` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |

### product-updates

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `product-updates/setProductUpdatesOptIn` | Signed in, no project | Features/Settings.cs | yes | - |

### projectContext

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `projectContext/getProjectContext` | Needs a `projectId` you can open | Features/ProjectContext.cs | yes | - |
| `projectContext/saveProjectGoal` | Needs a `projectId` you can open | Features/ProjectContext.cs | yes | - |
| `projectContext/updateProjectContext` | Needs a `projectId` you can open | Features/ProjectContext.cs | yes | - |

### projects

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `projects/archiveProject` | Needs a `projectId` you can open | Features/Projects.cs | yes | - |
| `projects/createProject` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/deleteArchivedProject` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/getArchivedProjects` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/getProjectAccess` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/getProjects` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/rememberLastProject` | Needs a `projectId` you can open | Features/Projects.cs | yes | - |
| `projects/restoreProject` | Signed in, no project | Features/Projects.cs | yes | - |
| `projects/saveOnboardingWebsite` | Needs a `projectId` you can open | Features/Projects.cs | yes | - |
| `projects/updateProject` | Needs a `projectId` you can open | Features/Projects.cs | yes | - |

### projectWebsite

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `projectWebsite/saveProjectWebsiteSetup` | Needs a `projectId` you can open | Features/ProjectWebsite.cs | yes | - |

### rank-tracking

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `rank-tracking/addTrackingKeywords` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/createRankTrackingConfig` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/estimateRankCheckCost` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getLatestRankResults` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getLatestRankRun` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getRankConfigTrend` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getRankKeywordHistory` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getRankPositionMatrix` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getRankTrackingConfigs` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getRankTrackingConfigSummaries` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/getScheduledRankChecksPaused` | Signed in, no project | Features/RankTracking.cs | yes | - |
| `rank-tracking/previewRankCheckCost` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/refreshTrackingKeywordMetrics` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/removeTrackingKeywords` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/setTrackingKeywordsPinned` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/triggerRankCheck` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |
| `rank-tracking/updateRankTrackingConfig` | Needs a `projectId` you can open | Features/RankTracking.cs | yes | - |

### reports

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `reports/deleteReport` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reports/getReport` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reports/listReports` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reports/shareReport` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reports/unshareReport` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |

### reportTemplates

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `reportTemplates/deleteReportTemplate` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reportTemplates/listReportTemplates` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |
| `reportTemplates/saveReportTemplate` | Needs a `projectId` you can open | Features/Reports.cs | yes | - |

### searchPerformance

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `searchPerformance/exportSearchPerformanceTable` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |
| `searchPerformance/getSearchPerformanceChanges` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |
| `searchPerformance/getSearchPerformanceDetail` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |
| `searchPerformance/getSearchPerformanceOpportunities` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |
| `searchPerformance/getSearchPerformanceReport` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |
| `searchPerformance/getSearchPerformanceTable` | Needs a `projectId` you can open | Features/SearchPerformance.cs | yes | - |

### serp-locations

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `serp-locations/prewarmSerpLocations` | Signed in, no project | Features/Places.cs | yes | - |
| `serp-locations/searchSerpLocations` | Signed in, no project | Features/Places.cs | yes | - |

### speed

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `speed/overview` | Needs a `projectId` you can open | Features/Speed.cs | no | speed.ts |
| `speed/report` | Needs a `projectId` you can open | Features/Speed.cs | no | speed.ts |
| `speed/run` | Needs a `projectId` you can open | Features/Speed.cs | no | speed.ts |
| `speed/vitals` | Needs a `projectId` you can open | Features/Speed.cs | no | speed.ts |

### stripe-projects

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `stripe-projects/getStripeProjectsLoginAccount` | Anyone | Features/Hosted.cs | yes | - |

### system

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `system/health` | Signed in, no project | Features/SystemHealth.cs | no | - |
| `system/retry` | Signed in, no project | Features/SystemHealth.cs | no | - |

### terms

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `terms/acceptTermsUpdate` | Signed in, no project | Features/Settings.cs | yes | - |

### tools-page

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `tools-page/checkImages` | Needs a `projectId` you can open | Features/Tools/PageCompare.cs | no | tools-make.ts |
| `tools-page/checkLinks` | Needs a `projectId` you can open | Features/Tools/LinkCheck.cs | no | tools-page.ts |
| `tools-page/checkPage` | Needs a `projectId` you can open | Features/Tools/PageCheck.cs | no | tools-page.ts |
| `tools-page/checkRedirects` | Needs a `projectId` you can open | Features/Tools/Redirects.cs | no | tools-page.ts |
| `tools-page/comparePages` | Needs a `projectId` you can open | Features/Tools/PageCompare.cs | no | tools-make.ts |
| `tools-page/preview` | Needs a `projectId` you can open | Features/Tools/PageCheck.cs | no | tools-page.ts |

### tools-site

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `tools-site/checkHreflang` | Needs a `projectId` you can open | Features/Tools/Hreflang.cs | no | tools-site.ts |
| `tools-site/checkRobots` | Needs a `projectId` you can open | Features/Tools/RobotsCheck.cs | no | tools-site.ts |
| `tools-site/checkSchema` | Needs a `projectId` you can open | Features/Tools/SchemaTool.cs | no | tools-site.ts |
| `tools-site/checkSitemap` | Needs a `projectId` you can open | Features/Tools/SitemapTool.cs | no | tools-site.ts |
| `tools-site/draftLlms` | Needs a `projectId` you can open | Features/Tools/LlmsTxt.cs | no | tools-site.ts |
| `tools-site/getBots` | Needs a `projectId` you can open | Features/Tools/RobotsCheck.cs | no | tools-site.ts |
| `tools-site/makeSitemap` | Needs a `projectId` you can open | Features/Tools/SitemapTool.cs | no | tools-site.ts |

### umami

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `umami/connectUmami` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `umami/disconnectUmami` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `umami/getUmamiConnection` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |
| `umami/listUmamiWebsites` | Needs a `projectId` you can open | Features/Analytics.cs | yes | - |

### workspace

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `workspace/getWorkspaceMergeStatus` | Signed in, no project | Features/Settings.cs | yes | - |
| `workspace/mergeLegacyWorkspaces` | Signed in, no project | Features/Settings.cs | yes | - |

### wrapped

| Function | Who may call it | Defined in | Contract | Web file |
| --- | --- | --- | --- | --- |
| `wrapped/getSeoWrapped` | Needs a `projectId` you can open | Features/Wrapped.cs | yes | - |
| `wrapped/getSeoWrappedPopup` | Needs a `projectId` you can open | Features/Wrapped.cs | yes | - |
| `wrapped/markSeoWrappedSeen` | Needs a `projectId` you can open | Features/Wrapped.cs | yes | - |

<!-- functions:end -->
