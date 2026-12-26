# Opening SEO Center from Chithii

**Contract version: `v1`.** SEO Center works on its own; this adds one way in. Code: `Auth/ChithiiLogin.cs`. Tests: `ChithiiLoginTests.cs`.

A Chithii project is connected with one press there ("Add SEO Center"). It then opens inside Chithii with the person already signed in.

## Setup

| `.env` | Meaning |
|---|---|
| `CHITHII_SECRET` | The secret both servers hold, at least 32 characters (`openssl rand -hex 32`). On Chithii's server it is `SEO_PROVISIONING_SECRET`. Empty or shorter: the connection is off |
| `CHITHII_ORIGINS` | Where Chithii is opened, separated by commas (`https://chithii.com,https://*.chithii.com`). Only these may show SEO Center inside a page |
| `CHITHII_HOME_CUSTOMER_ID` | The Chithii customer who runs this server |

The sign-in cookie is `SameSite=Lax`, so inside Chithii both must be on the same domain (`….chithii.com` and `seo.chithii.com`). Elsewhere, open SEO Center in its own tab.

## Requests

`POST /api/v1/integrations/…`, JSON, at most 64 KB, with `X-GetAssist-Timestamp` (unix seconds) and `X-GetAssist-Signature`: lowercase hex HMAC-SHA256 with the secret over `<timestamp>.<raw body>`. A request older or newer than five minutes is refused, and so is the same signature a second time. Every body has `hostCustomerId` and `hostProjectId`.

| Path | Extra fields | Answer |
|---|---|---|
| `/provision` | `contractVersion`, `workspaceName` or `projectName` | `workspaceId`, `connectionId`, `status` (`Active` or `Disabled`), `apiContractVersion`. The same answer every time for one project |
| `/connection/pause`, `/connection/resume` | | The same |
| `/sso/launch` | `subject` (16 to 128 letters and digits, never a Chithii id), `displayName`, `email`, `role` (`OWNER` or `MEMBER`), `returnPath` | `mode` (`signIn` or `link`), `launchPath` (`/chithii/open?code=…`), `expiresAtUtc` |

Errors are `{ "error": { "code", "message" } }`: 401 for anything wrong with the signature, 503 while no secret is set. No key is issued, because Chithii reads no SEO data.

## Who gets in

- **Teams.** The first project of the home customer opens the server's first team, the one that holds the service keys. Every other project gets a team of its own, which starts empty and connects its own keys: see [permissions.md](permissions.md#whose-keys).
- **New people** get an account. Whoever runs the Chithii project becomes the team's owner (administrator when it has an owner); everybody else is a member, who sees a website only after an administrator adds them to it.
- **Someone without an email in Chithii** gets in too, with a placeholder address (`…@chithii.invalid`) that no mail is ever sent to.
- **An email that already has an account** is connected after that account's password is typed once, because Chithii does not prove an email address. An account without a password chooses one in Settings first.
- **Several projects of one Chithii customer:** the same person keeps one account and moves between the teams.
- **Someone removed from a team** stays out until an administrator adds them again.
- **A code** works once, for two minutes.

## The other direction: leads go to Chithii

Separate from the sign-in above, and it uses Chithii's public API: the team pastes a Chithii API key under **Integrations → Chithii**. SEO Center posts interested leads to `POST {address}/api/public/v1/leads` and takes `lead.stage_changed` webhooks at `POST /hooks/chithii/{key}` (signature `X-Chithii-Signature: t=…,v1=` HMAC-SHA256 of `<t>.<body>`, five minutes, each event once). Details: [autopilot.md](autopilot.md#chithii). Code: `Autopilot/Chithii/`, `Integrations/ChithiiKey.cs`. Tests: `ChithiiTests.cs`.
