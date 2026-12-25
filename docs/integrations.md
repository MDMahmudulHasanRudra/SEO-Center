# Integrations

Each outside service is one class in `api/src/Seo.Api/Integrations`. It appears on the Integrations page of the app with its steps, its fields and a Test button. This page has one section per class. For each one it says what the service gives, what it costs, where the key comes from, what is sent to the service, how the test works and what the common messages mean. Every fact here is taken from the class. The services change their own pages and prices, so a step or a link can go stale; the app's card always shows the current steps the class holds.

The Integrations page is grouped as: start, google, ai, data, alerts and advanced. An integration is "on" when its required fields are set. It is a "problem" when a saved value can no longer be read or the last test failed.

## How a test and a save work

- **Save.** `integrations/save` checks the typed values first (`Pattern`, then the test). A failed test does not save unless the person chooses "save anyway". A passed test saves the values, plus anything the test found (for example the Telegram chat id).
- **Test.** `integrations/test` runs the test again on the saved values. The result is kept in `integration_checks`.
- **Recheck.** Every 6 hours (cron `23 */6 * * *`, `Integrations/IntegrationsPage.cs`) every connected integration is tested again. A new failure is written to the log once.
- **Remove.** Deletes the saved values and the check history. A value set in `.env` cannot be removed on the page, only replaced.
- **Who may change them.** Only an owner or admin of the organization that was created first on the server (`MayManage` in `Integrations/IntegrationsPage.cs`).

- **Quick connect.** `integrations/quick` recognizes a pasted key by its shape (`Integrations/QuickConnect.cs`, `KeyShapes`), then tests and saves it like a card does. A shape that several services share is sent to none of them: the person picks first. Google's `client_secret` JSON file is read in the browser.
- **OpenRouter sign-in.** Connects the AI helper without a key to copy: OpenRouter asks the person to approve, and sends a code to `/api/openrouter/callback` that the server exchanges for a key.

Cost words used below: **Free** (no charge), **Free plan** (free with limits), **Paid** (you pay the service for what you use).

## Google Search Console and Analytics (`google-signin`)

- **Gives:** Search Console clicks, impressions and positions; Google Analytics visitors and sales; daily free rankings for your site.
- **Cost:** Free. Set up once for everyone who uses the app.
- **Key:** A Google Cloud project with a Web application OAuth client. Fields: `Google:ClientId` (ends in `.apps.googleusercontent.com`) and `Google:ClientSecret`.
- **Steps the card gives:** turn on the Search Console API and both Analytics APIs; set up the sign-in screen and press Publish app (without it Google signs people out every 7 days); create a Web application client with all three redirect addresses.
- **Redirect addresses:** `<address>/api/gsc/oauth/callback` and `<address>/api/ga4/oauth/callback` (connecting Search Console and Analytics), and `<address>/api/auth/callback/google` (Sign in with Google). `<address>` is `PublicUrl` when set, otherwise the address the person opened (`Providers/Google.cs`, `Auth/GoogleLogin.cs`).
- **Scopes asked for:** `openid email profile`, `webmasters.readonly` (Search Console) and `analytics.readonly` (Analytics). A connection that does not grant the read-only scope is refused (`scope_not_granted`).
- **Sent to Google:** the OAuth requests. Afterwards the app reads your Search Console and Analytics data. Tokens are stored sealed in the `account` table.
- **Test:** sends a made-up authorization code with the client id and secret to Google's token address. `invalid_client` or `unauthorized_client` means the client is wrong. `invalid_grant`, `redirect_uri_mismatch` or `invalid_request` means Google knows the client, and the test passes.
- **Common messages:** "Google does not know this client ID and secret." Copy both again, without spaces. "Google gave an answer we didn't expect." Wait a minute; new clients can take a few minutes to work. Google may say the app is not verified: choose Advanced, then Continue (it is your own app).
- Connecting an account to a site happens on that project's Integrations page, under "This website".
- **Sign in with Google** uses the same client. It is offered on the sign-in page once the client is saved. A Google sign-in works only for an address that already has an account or an invitation; otherwise it is refused with `signup_closed`. An account that is already signed in can link Google from its Security settings (`Auth/GoogleLogin.cs`).

## Google speed tests (`google-api`)

- **Gives:** Lighthouse-style speed, accessibility and SEO scores for phone and computer; real-visitor loading numbers (Chrome UX Report); speed tests inside site checks.
- **Cost:** Free. One API key from Google Cloud.
- **Key:** Field `Google:ApiKey`, a key that usually starts with `AIza`. Enable the PageSpeed Insights API and the Chrome UX Report API. Restricting the key to those two APIs is recommended.
- **Sent to Google:** the page addresses you ask to test.
- **Test:** asks the Chrome UX Report about `https://web.dev` (404 counts as accepted, since it means no visitor data). Then starts one PageSpeed run for `https://example.com`. A slow answer that is cut off by the test's own time limit counts as accepted, because refusals come back at once.
- **Google reasons the app recognizes** (`Providers/PageSpeed.cs`): `API_KEY_INVALID` (the key is wrong or expired), `SERVICE_DISABLED` and `accessNotConfigured` (the API is not enabled in that project), `API_KEY_SERVICE_BLOCKED` and `REFERRER_BLOCKED` (the key's restrictions block the app). Each becomes a plain sentence with a fix on the card.

## AI helper (`ai`)

- **Gives:** the chat assistant, website research, prompt ideas for AI visibility, suggested questions and reports.
- **Cost:** Free plans with daily limits, depending on the provider. Each test of a connection uses one small request. Google may use text sent on its free plan to improve its products; in the EEA, Switzerland and the UK Google requires its paid plan. Send nothing private on a free plan.
- **Providers:** `gemini` (Google Gemini, free plan), `openrouter` (free models unless you type another), `groq`, `mistral`, `ollama` and `lmstudio` (on this computer, no key), `other` (any OpenAI-compatible service).
- **Key:** Fields `Ai:Provider`, `Ai:ApiKey`, `Ai:Model` (optional; `default` goes back to the usual model), `Ai:BaseUrl` (only for Ollama, LM Studio and other). Key pages are in the steps: Google AI Studio, OpenRouter, Groq, Mistral; Ollama is downloaded from ollama.com.
- **Sent to the provider:** the chat messages, plus the page text and search results the assistant reads for a question. A key is sent as a bearer token. Ollama and LM Studio are called without a key.
- **Test:** for Ollama and LM Studio the model list; for OpenRouter (unless a free model is chosen) a key check; for the others one small chat request that asks the model to call a `ping` tool. A `429` counts as connected, since the key is fine and only the limit is in the way.
- **Common messages:** "Paste your {provider} API key." "This looks like a key from {provider}." (keys starting `gsk_`, `sk-or-` or `AIza` are recognized.) "{provider} does not have the model ...". "Connected. ... answers, but did not use a tool when asked, so the chat may not be able to look things up." For Ollama: "is not answering" (start it, or use `localhost` instead of `host.docker.internal` when the app runs without Docker).
- `other` must use `https://` and a public address, unless the server allows private addresses for this purpose (`web.AllowsPrivate`).

## Web search (`web-search`)

- **Gives:** the chat assistant can search the web for current pages and sources.
- **Cost:** Both services have a free allowance without a card. Your search words are sent to the service you choose.
- **Providers:** Tavily (`WebSearch:Provider` = `tavily`, the default) and Exa (`exa`). Key in `WebSearch:ApiKey`. Steps: create a free account and copy the key.
- **Test:** Tavily: a usage request. Exa: an empty search request, which Exa refuses after it has checked the key (400 or 422 counts as accepted). Neither costs a search.
- **Common messages:** "did not accept this key" (copy it again, and check the service matches the key). "The key works, but the allowance is used up." "is busy" (try later).

## DataForSEO (`dataforseo`)

- **Gives:** exact search volumes, difficulty and cost per click; live Google rankings in any city; competitors' keywords; every backlink of a website; what people ask ChatGPT and Google AI about you. Also the Google results and local grid of the rank tools.
- **Cost:** Paid. You pay DataForSEO for what you use. New accounts start with a small free balance. The Data spend page shows what each feature cost.
- **Key:** Fields `DataForSeo:Login` (API login) and `DataForSeo:Password` (API password, which is not the account password). Both are on DataForSEO's API Access page. An older field `DataForSeo:ApiKey` still counts.
- **Sample mode:** a value of `sample` (for example `DATAFORSEO_API_KEY=sample` in `.env`) returns made-up numbers, for looking around. Nothing is sent to DataForSEO.
- **Sent to DataForSEO:** the keywords, domains, addresses and places that the features ask about.
- **Test:** one request for the account's data. Checks the login, then the balance. An empty balance is reported as a problem, not as a connection failure.
- **Common messages:** "DataForSEO did not accept this login and password." (copy both again from API Access; the API password is different). "DataForSEO answered, but not with your account." (confirm your email at DataForSEO). "The login works, but the balance is empty." (add money on DataForSEO's billing page).

## Bing Webmaster Tools (`bing`)

- **Gives:** which websites Bing has verified for you; links to your website with the words they use; Bing searches, clicks and position; an IndexNow submission for changed pages.
- **Cost:** Free from Microsoft. It covers only websites you have proven are yours. Bing does not list every link.
- **Key:** Field `Bing:ApiKey`. In Bing Webmaster Tools: Settings, API Access, Generate API Key.
- **Sent to Bing:** your key, in the address of each request. The Bing web client is set up not to log its requests (`Program.cs`).
- **Test:** lists your sites and reports how many are verified.
- **Common messages:** "Copy the key again from Settings, API Access." (the key was refused). "Try again in a few minutes." (Bing is busy).

## Open PageRank (`openpagerank`)

- **Gives:** a link score from 0 to 10 for any website, with its history; how many websites link to a site. Used in the domain profile.
- **Cost:** Free for 30,000 lookups a month. A free key works from one internet address only.
- **Key:** Field `OpenPageRank:ApiKey`, starts with `opr_`. Keys from the old DomCop service do not work.
- **Steps:** sign in at Keywords Everywhere (which now runs Open PageRank); put the public IPv4 address of the computer that runs the app on the account page; create a key on the Open Page Rank tab. The IP can be changed once a week.
- **Sent:** the domains you look up, and the key as a bearer token.
- **Test:** the usage request. Reports how many lookups are left this month.
- **Common messages:** "Open PageRank only accepts a free key from one internet address, and this app is calling from a different one." The fix names the address the app found. "This month's free Open PageRank lookups are used up." (they start again next month). "Open PageRank did not accept this key." (make a new one).

## SerpApi (live Google checks) (`serpapi`)

- **Gives:** a "Check live now" button on the rankings page: where a keyword stands on Google right now, from a country or city, on phone or computer.
- **Cost:** Free plan: 250 searches a month, no more than 50 an hour. SerpApi is a separate company that reads Google's results for you.
- **Key:** Field `SerpApi:ApiKey` (the private key from SerpApi's API key page). Optional `SerpApi:MonthlyBudget` (empty means 250). The app counts every check and stops at that number.
- **Sent to SerpApi:** the keyword and the place of the check.
- **Test:** reads the account page, which uses no searches. Reports how many searches are left.
- **Common messages:** "SerpApi did not accept this key." (copy it again). "SerpApi is not answering properly." (try in a few minutes).

## context.dev (`context-dev`)

- **Gives:** optional. News, company and people research, screenshots and harder-to-reach pages for the chat assistant. The assistant already reads web pages without it.
- **Cost:** a free plan with limited credits; after that you pay context.dev. Pages and search words you ask for are sent to them.
- **Key:** Field `ContextDev:ApiKey`, from the context.dev dashboard.
- **Test:** reads the usage page, which costs no credits.
- **Common messages:** "The key works, but your context.dev credits are used up." (wait for the refill or add credits). "context.dev did not accept this key." (copy it again). "context.dev is busy." (try in a minute).

## Google map pictures (`google-maps`)

- **Gives:** Google's map design on the Local SEO maps. Without it, maps use OpenStreetMap.
- **Cost:** Google includes a monthly free allowance of map tiles, then charges. Google asks for a billing card even for the free allowance.
- **Key:** Field `GoogleMaps:ApiKey`. Enable the Map Tiles API, add billing to the project, and restrict the key to that API.
- **Sent to Google:** the map tile requests. The server makes them with the key for the browser, through `/api/local-seo/maps/...` (`web/src/client/features/local-seo/GoogleMapsTiles.tsx`).
- **Test:** starts a map tile session, which Google does not bill. Reports whether Google accepted the key.
- **Common messages:** "Google did not accept this key." Check that the Map Tiles API is enabled, billing is set up, and the key is not restricted to something else.

## Email (`email`)

- **Gives:** alerts by email; the Monday report; the email channel for alerts. It also sends invitations, password reset links and the message that confirms an address.
- **Cost:** Free with Gmail (about 500 a day), Brevo (300 a day) or SMTP2GO (1,000 a month). Another mail server is allowed too.
- **Fields:** `Smtp:Provider` (`gmail`, `brevo`, `smtp2go` or `other`), `Smtp:User`, `Smtp:Password`, `Smtp:From`, and for another server `Smtp:Host` and `Smtp:Port` (port 465 is refused; use 587 or 2525). The presets are `smtp.gmail.com`, `smtp-relay.brevo.com` and `mail.smtp2go.com`, all on port 587.
- **Gmail:** turn on 2-Step Verification, then create an app password. Spaces in the 16 letters are removed for you. Your normal password does not work.
- **Sent:** the alert or report text, to the addresses of the people who asked for it.
- **Test:** connects, starts encryption when the server offers it, signs in and quits. Nothing is sent. The test also finds the sender address (`Smtp:From`) for Gmail and other servers.
- **Common messages:** "Use a 16-letter app password, not your Google password." "The mail server did not accept this user name and password." "Couldn't talk to {host} on port {port}." (check the name, the port and the network). "Enter the address to send from." (use an address you verified with the mail service).
- `Smtp:Tls` is read from configuration, not from the form.

## Telegram (`telegram`)

- **Gives:** alerts on your phone through your own bot: site down and back up, traffic drops, the Monday report.
- **Cost:** Free.
- **Fields:** `Telegram:BotToken` (from BotFather, `/newbot`), and `Telegram:ChatId` (optional; found for you).
- **Steps:** in Telegram, create a bot with BotFather; open the bot, press Start and send a message (or add it to a group and send `/start`); press Connect.
- **Sent:** the alert text, to the chat, through `api.telegram.org`.
- **Test:** checks the token, then finds the chat from the newest message to the bot. The chat id is saved.
- **Common messages:** "Telegram did not accept this token." (copy it again from BotFather). "Nobody has written to your bot yet." (open the bot, press Start, send a message, then press Connect again).

## Discord (`discord`)

- **Gives:** alerts in a Discord channel.
- **Cost:** Free.
- **Field:** `Discord:WebhookUrl`, which must start with `https://discord.com/api/webhooks/`. Get it from the channel's settings, Integrations, Webhooks, New Webhook, Copy Webhook URL.
- **Sent:** the alert text (up to 2,000 characters) to that channel. Mentions are switched off.
- **Test:** reads the webhook (it returns the webhook's name). Nothing is posted.
- **Common message:** "Discord does not know this webhook." (copy the URL again; it may have been deleted).

## Slack (`slack`)

- **Gives:** alerts in a Slack channel.
- **Cost:** Free.
- **Field:** `Slack:WebhookUrl`, which must start with `https://hooks.slack.com/services/`. Create an app from scratch, switch on Incoming Webhooks, Add New Webhook to Workspace.
- **Sent:** the alert title and text to that channel.
- **Test:** posts an empty message on purpose. A real webhook answers 400 and names the missing text, which means it is valid. Nothing appears in the channel.
- **Common message:** "Slack did not accept this webhook." (copy the URL again; the app or channel may have been removed).

## ntfy (`ntfy`)

- **Gives:** push notifications on your phone with the free ntfy app. No account.
- **Cost:** Free on ntfy.sh. Anyone who knows the topic name can read the messages.
- **Field:** `Ntfy:Topic`, 12 to 64 letters, digits, `-` or `_`. Leave it empty to have a random one made. Treat it like a password.
- **Sent:** the alert title, text and link to `ntfy.sh` under that topic.
- **Test:** reads the topic (it polls, and sends nothing). Shows the topic to subscribe to in the app.
- **Common message:** "ntfy.sh did not answer properly. Try again in a minute."

## Chithii (`chithii`)

- **Gives:** SEO Center opens inside a Chithii workspace, already signed in (`Auth/ChithiiLogin.cs`).
- **Cost:** Part of Chithii.
- **Fields:** `Chithii:Secret` (starts with `cas_`; Chithii shows it once, under Apps, Connect your software; the sign-in path there is `/chithii/launch`, already filled in), and `Chithii:Address` (default `https://app.chithii.com`).
- **How it works:** Chithii sends the person to `/chithii/launch` with a token signed with the secret. It works once, for two minutes. Every app connected to Chithii has its own secret, so a token made for another app is refused.
- **New people** join the server's first organization as a **member**, whatever their role in Chithii. A member sees a website only after an administrator adds them to it. Someone removed from the team stays out.
- **An email that already has an account** is connected only after that account's password is typed once, because Chithii does not prove an email address.
- **Framing:** while connected, that one Chithii address may show the app inside its page. The sign-in cookie is `SameSite=Lax`, so inside Chithii both must be on the same domain (`app.chithii.com` and `seo.chithii.com`). On another domain, choose "Open in a new tab" in Chithii.
- **Test:** none is possible from here; opening SEO Center from Chithii is the test.
- **Common messages:** "This link has expired" (open it again from Chithii; if it stays, renew the secret there and paste the new one here).

## Where the sample and real data come from

DataForSEO and the AI helper accept the value `sample`, which makes their features show made-up numbers or answers. The AI helper's test says so on its card. A real key replaces the sample.

## Adding an integration

See [architecture.md](architecture.md#how-to-add-an-integration).
