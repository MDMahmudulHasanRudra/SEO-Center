# Security

What the server does on its own, and the few settings that matter. Plain `http://localhost` needs none of them.

## Settings (environment variables or `.env`)

| Setting | Default | Meaning |
|---|---|---|
| `PublicUrl` | empty | The address people use. When it starts with `https://`, requests for that host count as https. |
| `TrustedProxies` | empty (off) | IP addresses or ranges of your reverse proxy, such as `172.16.0.0/12`. Only they may say who the caller is (`X-Forwarded-For`, `X-Forwarded-Proto`). Name only the proxy's own network. |
| `MaxRequestBytes` | 10000000 | Largest request accepted. |
| `RateLimits:Expensive` | 120 | Calls a minute, per person, that fetch websites, use AI quota or send messages. |
| `RateLimits:Mcp` | 300 | Calls a minute per connected app. |
| `Crawler:AllowPrivateHosts` | false | Lets website checks reach your own network. Leave off on a public server. |

The server refuses to start when `PublicUrl` is https and the database still has the built-in password. Change the
database user's password, set `DB_PASSWORD` to it, and start again.

Without `TrustedProxies`, everyone behind a proxy shares one address, so the sign-in limit (10 tries a minute) is
shared too. Set it whenever there is a proxy.

WordPress sends the connection password back in the address `/connect/wordpress`. Your reverse proxy must not log that address: `deploy/nginx-seo.conf` switches its log off, and the supplied Caddy setup keeps no access log.

## Headers

- Content-Security-Policy on every answer (`Core/WebSecurity.cs`). Shared reports and embeds send their own.
- `nosniff`, `Referrer-Policy`, `Permissions-Policy`, and on https `Strict-Transport-Security` (one year).
- App pages can be framed only by the app itself and, while Chithii is connected, by the addresses in `CHITHII_ORIGINS` ([chithii.md](chithii.md)). Embeds (`/e/…`) can be framed by any site, on purpose.

### Outside addresses the interface loads

Found by searching `web/src` and the built JavaScript and CSS for addresses, `<img>`, `<iframe>`, `<script>`, tiles and workers.

| From | What | Allowed by |
|---|---|---|
| `www.google.com/s2/favicons` (redirects to `*.gstatic.com`) | site icons | `img-src https:` |
| `tile.openstreetmap.org` | map tiles | `img-src https:` |
| audited websites, any address | pictures in page previews | `img-src https: http:` |

Scripts, styles, fonts, data requests, frames and workers all come from the app itself. Google Maps tiles are
fetched by the server and served from the app. Turnstile and PostHog code is in the source but not switched on in
this build; turning either on means adding its address to the policy.

## Cookies and other websites

The session cookie is `HttpOnly`, `SameSite=Lax`, and `Secure` on https. Changes under `/api` are refused when the
browser says another website sent them (`Sec-Fetch-Site`, `Origin`).

## Fetching addresses people type

`Crawl/PublicWeb.cs` looks a name up once, drops every private, loopback, link-local and metadata address, and
connects to what is left. Redirects are followed one hop at a time, each checked the same way. The headless browser
reaches the web only through `Crawl/BrowserProxy.cs`, which uses the same check. An AI server typed as "Other" is
checked at every call. Ollama and LM Studio are meant to be on your computer and are not checked.

Not covered: the mail server typed by an administrator (it is often on the local network).

## Logs

Secret parts of share, embed and map addresses are written as `…`.

## Packages (checked December 2026)

- Server and tests: `dotnet list package --vulnerable --include-transitive` reports none.
- Web: `pnpm audit --prod` reports 8. Seven are `better-auth` (only its browser client is used here; the sign-in
  server is this app's own .NET code). One is `papaparse` (slow parsing of a crafted CSV in the reader's own browser).
  Update `better-auth` to 1.7.16 or later and `papaparse` to 5.7.1 or later at the next dependency update.
