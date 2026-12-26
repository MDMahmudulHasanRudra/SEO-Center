# What SEO Center is

SEO Center is a self-hosted SEO workspace for your own websites. One server holds one or more organizations. Each organization holds projects, one per website. The app collects data from free services and from paid services you connect, shows it in a web app, sends alerts and a weekly report, and offers the same data to AI assistants through an MCP server at `/mcp`. The interface comes from OpenSEO, which is MIT licensed; its notice is in `docs/OPEN-SEO-LICENSE.txt` and stays there.

## Who uses it

- **The owner** is the first person to sign up. The owner can hand the team over to someone else.
- **Administrators** create projects, connect services and invite people.
- **Members** see only the projects they were given.
- **AI assistants** (Claude, ChatGPT and other MCP clients) use the data through an API key or an OAuth connection that a person sets up. See [api.md](api.md).

## Main jobs

- **Check a website**: a site audit reads up to 10,000 pages of a site and lists the problems (titles, headings, links, images, structured data, indexing). The site monitor checks that the site is up every five minutes.
- **Track keywords**: rank tracking follows chosen keywords on Google on a schedule. Free rankings come from Search Console.
- **Research keywords**: keyword ideas from Google's suggestions and Wikipedia, saved keywords with tags, search results for a keyword.
- **Watch search traffic**: Search Console clicks, impressions and positions, and Analytics visitors from Google Analytics 4, Plausible, Umami or PostHog.
- **Track AI answers**: AI visibility asks ChatGPT, Gemini, Google AI Overviews, Google AI Mode, Claude and Perplexity your questions, and records which brands and sources they name.
- **Local SEO**: rank grids for a business across an area, and nearby businesses from OpenStreetMap.
- **Backlinks and domain**: who links to a site (DataForSEO, or your own Bing Webmaster data), and a profile of a domain (DNS, registration, links score).
- **Reports**: saved reports, report templates, and shareable links.
- **Alerts**: email, Telegram, Discord, Slack and ntfy. A weekly report on Monday.

## Modules

Each page sits under a project, at `/p/{projectId}/...` unless noted.

| Page | Path | What it is for | What it needs |
| --- | --- | --- | --- |
| Dashboard | `/p/{projectId}` | Overview and the first-run steps | Nothing |
| Keywords and saved keywords | `keywords`, `saved` | Keyword ideas, volumes, saved lists | Volumes need DataForSEO; ideas work without it |
| Rank tracking | `rank-tracking` | Positions of chosen keywords on Google, on a schedule | DataForSEO (paid) for Google positions |
| Site audit | `audit` | Site check, issues, schedules, Lighthouse scores | Nothing for the crawl. Lighthouse uses DataForSEO or Google speed tests when connected |
| Site monitor | `monitor` | Up and down checks every 5 minutes; where alerts go | Nothing; alert channels are optional |
| Search performance | `search-performance` | Search Console clicks, impressions, positions, changes | Google Search Console (Google connection) |
| Analytics | in the project connections | Visitors and conversions from GA4, Plausible, Umami or PostHog | The connection for that service |
| AI visibility | `ai-visibility` | Tracks answers from AI engines to your prompts | An AI helper key and DataForSEO |
| Prompt explorer | `prompt-explorer` | Ask one question of an AI engine and see the answer and sources | An AI helper key |
| Backlinks | `backlinks` | Links to the site and the newest ones | DataForSEO, or Bing Webmaster Tools for your own site |
| Domain | `domain` | Facts about a domain: DNS, registration, links score | Nothing for the basic facts; the links score needs Open PageRank |
| Local SEO | `local-seo` | Rank grid for a business; nearby businesses | DataForSEO for the grid; OpenStreetMap for nearby places (no key) |
| Speed | `speed` | Speed test of one page on phone and computer | Google speed tests key; visitor numbers need the Google Search Console and Analytics card set up |
| Reports | `reports`, `reports/templates` | Save, share and template reports | Nothing to save a report. The assistant writes reports, which needs the AI helper |
| Context | `context` | Facts about the business the assistant should know | Nothing |
| Brand lookup | `brand-lookup` | Company and brand facts | See the page |
| Free tools | `free-tools` | 17 quick checks and makers, in four groups (listed below) | Nothing |
| Wrapped | `wrapped` | A look back at what improved, against the same period before | Search Console |
| Integrations | `integrations` | Keys and connections for this website | An owner or administrator |
| Settings | `/settings` | Your details, the team, API keys, Data spend | Nothing |
| Assistant | `/agent` | Chat that looks things up in your own data | An AI helper key |

## Free tools

The Free tools page has 17 tools in four groups. None needs a connection, and none costs anything.

| Group | Tools |
| --- | --- |
| Check a page | Page checker; Google and social preview; Broken links; Image checker; Compare with a competitor |
| Check a site | Can Google and AI read my site?; Sitemap check and maker; Redirects and safety; Language versions |
| Write and plan | Title and description maker; Text checker; Keyword grouping; Campaign link maker |
| Make files | Rich result code; Guide file for AI (experimental); robots.txt maker; Redirect rule maker |

## Free, needs a key, needs a paid key

Costs are the ones the Integrations page shows. The details are in [integrations.md](integrations.md).

**Works with no key at all:** site audit, site monitor, free tools, keyword ideas (Google suggestions and Wikipedia), nearby businesses (OpenStreetMap), and the basic domain facts.

**Free, needs one key or sign-in (set up once by an administrator):**

| Connection | Unlocks |
| --- | --- |
| Google Search Console and Analytics | Real clicks, positions and visitors; free daily rankings; Sign in with Google |
| Google speed tests | Speed and quality scores; visitor numbers from Chrome UX Report |
| AI helper (Gemini, OpenRouter, Groq, Mistral, Chithii AI, or Ollama on this computer) | The assistant, reports, prompt ideas. Some providers have free plans |
| Web search (Tavily or Exa) | The assistant can search the web. Free allowance |
| Bing Webmaster Tools | Links and searches on Bing for your own site |
| Open PageRank | Link score for domains. Free, one internet address only |
| SerpApi | Live Google checks. Free plan of 250 searches a month |
| context.dev | Extra research for the assistant. Free plan with limited credits |
| Google map pictures | Google's maps on the Local SEO page. Needs a billing card, with a free allowance |
| Email | Alerts, the weekly report, invitations, password reset links and address confirmation. Needs an SMTP mail server |
| Telegram, Discord, Slack, ntfy | Alerts and the weekly report. Free |

**Paid:** DataForSEO. You pay DataForSEO for what you use: exact volumes, live Google rankings, backlinks, AI answers. New accounts start with a small balance. An AI helper on a paid model is paid by its provider.

**Sample data:** with `DATAFORSEO_API_KEY=sample` (or the same for `OPENROUTER_API_KEY`) in `.env`, the paid features show made-up numbers and answers, for looking around. Nothing is sent. Empty the value to go back.

## What it deliberately does not do

- **No payments, plans or invoices.** The billing functions say so. Each data provider bills the account whose key you connected.
- **No public sign-up.** The first account creates the team. Everyone else needs an invitation link.
- **Invitations and password reset need email.** Without the Email card, an invitation is a link the inviter passes on, and an administrator resets a password from the command line.
- **It does not host your website.** It changes nothing on it. IndexNow submissions tell search engines about the addresses you choose.
- **It contacts outside services** only for the connections you set up, the free sources named above, and the addresses you ask it to check.

## Limits

| What | Limit |
| --- | --- |
| Pages in one site audit | 10 to 10,000 (default 50) |
| Keywords in one rank tracking add | 5,000 |
| Keywords in free rankings | 500 |
| Report templates per project | 10 |
| Report size | 500,000 characters; 10,000 reports per project; 5 GB per workspace |
| Invitations | 20 waiting at once per organization; each lasts 7 days; 50 made per day per organization |
| Password | 8 to 128 characters |
| Session | 30 days |
| Sign-in attempts | 10 a minute from one address |
| Sitemap | 50,000 addresses per file, 20 files |
| Bing lookups | 300 requests per sync; 10,000 links shown; 50,000 imported |

The same limits are checked by the server, and they are listed with their source in [api.md](api.md#limits).
