# Feature status

All 208 functions of `web/contracts/functions.tsv`. Checked with the automated tests in `api/tests/Seo.Tests` and by reading the server code. **No real outside provider was called**: every service below was played by a fake server inside the tests, or by built-in sample data.

## Count per status

| Status | Count |
|---|---|
| Works without keys | 115 |
| Works with a service (fake server only) | 37 |
| Sample data only | 38 |
| Partial | 0 |
| Off on purpose | 14 |
| Not called | 4 |
| Broken | 0 |
| **Total** | **208** |

Services played by a fake server: Google Analytics 3, Google PageSpeed 2, Google Search Console 13, Google map pictures 1, Google sign-in 4, IndexNow 1, Plausible 4, PostHog 4, Umami 4, an AI helper 1.

## Partial and broken

None found. "Not called" rows have not been seen to work either way.

## Not called

| Function | What blocks it |
|---|---|
| Get ai research setup | A finished setup was never read (it reads the project's own website over the internet) |
| Start ai research setup | Same block |
| Save crawler credential | Needs signature values from a real Shopify shop |
| Check index now key files | The found, missing and wrong answers need the project's real website over https |

## The website check, end to end

`AuditFlowTests` serves a small site on this computer, runs a check to its end and compares every reported problem with what was planted: a missing title, a shared title, a missing description, a link to a missing page, an image without alt text, a noindex page and a redirect chain, each on the right page, with no problem on healthy pages. Two limits:

- A single redirect is listed on the pages screen (status 301 and target) but is not reported as a problem. There is no rule for it; only chains and loops are.
- The pages and issues downloads (CSV, JSON, Sheets) are built in the browser from the same answers the test checks. The browser code was not run.

## Every function

Status key: **Works** = the real path ran in a test without keys. **Works with X (fake)** = it ran against a fake server standing in for X. **Sample** = only seen with made-up sample data; the real provider was not tried. **Off on purpose** = a deliberate stub. **Partial** = an empty answer with no reason. **Not called** = the successful path was never run.

### Account

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get account deletion status | See what deleting your account would remove | Works | `account-deletion/getAccountDeletionStatus`; Audit1Tests |  |
| Request account deletion | Delete your own account | Works | `account-deletion/requestAccountDeletion`; AuthFlowTests (deletes for real); Audit1Tests (refusal) | Permanent |

### AI chat

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get agent access | Open the chat page | Works | `agent/getAgentAccess`; Audit1Tests | Always answers yes |
| Rate agent reply | Thumbs up or down on a reply | Works | `agent/rateAgentReply`; AuditFlowTests | Rates a sample reply |
| Get chat history | Read past chats | Works | `agent/getChatHistory`; AuditFlowTests |  |
| Get chat updates | See a reply that is still arriving | Works | `agent/getChatUpdates`; Audit1Tests (empty list) | A filled list was not seen |
| Get suggested question | Get a suggested next question | Sample | `agent/getSuggestedQuestion`; Audit1Tests (no suggestion) | No suggestion was seen. Needs an AI helper for one |
| Send message | Ask the assistant a question | Sample | `agent/sendMessage`; AuditFlowTests; no key: 424 (Audit1Tests) | Sample answer only; no AI provider was asked |
| Stop reply | Stop a reply | Works with an AI helper (fake) | `agent/stopReply`; AuditFlowStopTests (stops a reply while it is being written; the next question is answered) |  |

### AI search and AI visibility

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Explore prompt | Ask AI engines one question | Sample | `ai-search/explorePrompt`; Audit1Tests | Needs DataForSEO; answers are cached, so a repeat after removing the key still shows them |
| Generate ai visibility prompts | Get suggested questions to track | Sample | `ai-visibility/generateAiVisibilityPrompts`; Audit1Tests; no key: 424 | Needs an AI helper |
| Research ai visibility prompts | Research questions for a keyword | Sample | `ai-visibility/researchAiVisibilityPrompts`; AuditFlowTests (run to its end) | Needs an AI helper |
| Get ai research setup | See how the automatic setup is doing | Not called | `ai-visibility/getAiResearchSetup`; Audit1Tests saw none/running | A finished setup was never read (it reads the project's own website over the internet) |
| Start ai research setup | Start the automatic setup | Not called | `ai-visibility/startAiResearchSetup`; Audit1Tests saw it start | Same block |
| List ai research keywords | See the research keywords | Works | `ai-visibility/listAiResearchKeywords`; Audit1Tests |  |
| Update ai research keywords | Add or remove research keywords | Works | `ai-visibility/updateAiResearchKeywords`; Audit1Tests |  |
| Get ai visibility tracker | See what is tracked | Works | `ai-visibility/getAiVisibilityTracker`; Audit1Tests |  |
| Save ai visibility tracker | Save questions and engines | Works | `ai-visibility/saveAiVisibilityTracker`; AuditFlowTests |  |
| Estimate ai visibility cost | See what a check costs | Works | `ai-visibility/estimateAiVisibilityCost`; Audit1Tests (no prompts yet) | A non-zero estimate was not checked |
| Set ai visibility schedule | Turn regular checks on or off | Sample | `ai-visibility/setAiVisibilitySchedule`; AuditFlowTests | Turning on needs DataForSEO |
| Run ai visibility check | Run a check now | Sample | `ai-visibility/runAiVisibilityCheck`; AuditFlowTests | Needs DataForSEO |
| Get ai visibility run | Watch a check finish | Sample | `ai-visibility/getAiVisibilityRun`; AuditFlowTests |  |
| Get ai visibility results | See which answers mention you | Sample | `ai-visibility/getAiVisibilityResults`; AuditFlowTests |  |
| Get ai visibility sources | See the pages the answers cite | Sample | `ai-visibility/getAiVisibilitySources`; AuditFlowTests |  |
| Get ai visibility trend | See change over time | Sample | `ai-visibility/getAiVisibilityTrend`; AuditFlowTests |  |
| Get ai visibility trend breakdown | See which brands and pages changed | Sample | `ai-visibility/getAiVisibilityTrendBreakdown`; AuditFlowTests |  |
| Get ai visibility answer | Read one answer | Sample | `ai-visibility/getAiVisibilityAnswer`; AuditFlowTests |  |
| Export ai visibility data | Download the answers (JSON or CSV) | Sample | `ai-visibility/exportAiVisibilityData`; AuditFlowTests downloads both |  |

### Visitor analytics

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get analytics dashboard report | See visitor numbers | Works with Google Analytics (fake) | `analytics/getAnalyticsDashboardReport`; ConnectionTests | Without a connection: "not connected" |
| Get project analytics sources | See which analytics tools are connected | Works | `analytics/getProjectAnalyticsSources`; ConnectionTests |  |
| Set active analytics provider | Choose the analytics tool to show | Works with Plausible (fake) | `analytics/setActiveAnalyticsProvider`; ConnectionTests |  |

### Website check (site audit)

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Start audit | Check a website | Works | `audit/startAudit`; AuditFlowTests (whole check of a local test site) | JavaScript rendering was not part of the test |
| Get audit status | Watch the check | Works | `audit/getAuditStatus`; AuditFlowTests |  |
| Get audit summary | See the overview and speed scores | Works | `audit/getAuditSummary`; AuditFlowTests (speed scores from a fake Google) | Speed scores need a Google key or DataForSEO |
| Get audit pages | See every page (also the pages download) | Works | `audit/getAuditPages`; AuditFlowTests | The download file is built in the browser and was not run |
| Get audit issues | See every problem (also the issues download) | Works | `audit/getAuditIssues`; AuditFlowTests: each planted fault on its page, none elsewhere | A single redirect is not a problem, only a chain or loop. The download file is built in the browser and was not run |
| Get audit history | See earlier checks | Works | `audit/getAuditHistory`; Audit1Tests |  |
| Get crawl progress | See pages being read | Works | `audit/getCrawlProgress`; AuditFlowTests | Empty once the check ends |
| Delete audit | Delete a check | Works | `audit/deleteAudit`; Audit1Tests | Stopping a running check by deleting it was not tested here |
| Get audit capabilities | See whether JavaScript pages can be read | Works | `audit/getAuditCapabilities`; Audit1Tests |  |
| Get audit schedule | See the automatic check settings | Works | `audit/getAuditSchedule`; Audit1Tests |  |
| Save audit schedule | Check the website weekly or monthly | Works | `audit/saveAuditSchedule`; Audit1Tests | With speed tests it needs a Google key or DataForSEO. A scheduled check starting by itself was not run |

### Backlinks

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get backlinks overview | See how many sites link to you | Sample | `backlinks/getBacklinksOverview`; Audit1Tests | Needs DataForSEO |
| Get backlinks rows | List the links | Sample | `backlinks/getBacklinksRows`; Audit1Tests | Needs DataForSEO |
| Get backlinks referring domains | List linking sites | Sample | `backlinks/getBacklinksReferringDomains`; Audit1Tests | Needs DataForSEO |
| Get backlinks top pages | See your most linked pages | Sample | `backlinks/getBacklinksTopPages`; Audit1Tests | Needs DataForSEO |

### Billing (off: self-hosted)

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get billing account | Plan status | Off on purpose | `billing/getBillingAccount`; Hosted.cs stub | Always "paid" |
| Create plan checkout | Buy a plan | Off on purpose | `billing/createPlanCheckout`; refuses |  |
| Report checkout start | Note a checkout | Off on purpose | `billing/reportCheckoutStart`; does nothing |  |
| Preview plan upgrade | Preview an upgrade | Off on purpose | `billing/previewPlanUpgrade`; refuses |  |
| Upgrade plan | Upgrade | Off on purpose | `billing/upgradePlan`; refuses |  |
| Create top up checkout | Buy credit | Off on purpose | `billing/createTopUpCheckout`; refuses |  |
| Set auto reload | Automatic top-up | Off on purpose | `billing/setAutoReload`; refuses |  |
| Create billing portal session | Manage payment | Off on purpose | `billing/createBillingPortalSession`; refuses |  |
| List billing invoices | See invoices | Off on purpose | `billing/listBillingInvoices`; Audit1Tests | Always empty |
| Set invoice emails | Invoice emails | Off on purpose | `billing/setInvoiceEmails`; refuses |  |
| Get billing usage | See what paid providers cost per day | Works | `billing/getBillingUsage`; Audit1Tests | No real provider spend was recorded |

### Settings and connections

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get seo api key status | See whether DataForSEO is connected | Works | `config/getSeoApiKeyStatus`; Audit1Tests |  |
| List crawler credentials | See saved shop access keys | Works | `crawlerAccess/listCrawlerCredentials`; Audit1Tests (empty) | A saved key was not seen |
| Save crawler credential | Let the check into a protected Shopify shop | Not called | `crawlerAccess/saveCrawlerCredential`; Audit1Tests got the refusal | Needs signature values from a real Shopify shop |
| Delete crawler credential | Remove a shop access key | Works | `crawlerAccess/deleteCrawlerCredential`; Audit1Tests | Only with nothing to remove |
| Get currency | See the display currency | Works | `currency/getCurrency`; Audit1Tests | Euro and pound rates come from api.frankfurter.dev, not called in tests |
| Set currency | Choose the display currency | Works | `currency/setCurrency`; Audit1Tests |  |

### Dashboard

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get dashboard activation | See the getting-started steps | Works | `dashboard/getDashboardActivation`; EasyTests |  |
| Get dashboard overview | See the latest website check | Works | `dashboard/getDashboardOverview`; Audit1Tests (no matching check) | The filled card was not seen |
| Dismiss dashboard analytics card | Hide the analytics card | Works | `dashboard/dismissDashboardAnalyticsCard`; Audit1Tests |  |
| Dismiss dashboard agent card | Hide the assistant card | Works | `dashboard/dismissDashboardAgentCard`; Audit1Tests |  |
| Set dashboard step dismissed | Skip a getting-started step | Works | `dashboard/setDashboardStepDismissed`; EasyTests |  |
| Get dashboard keywords | See top search words | Works with Google Search Console (fake) | `dashboard/getDashboardKeywords`; AuditFlowTests |  |
| Get dashboard backlinks | See new and lost links | Sample | `dashboard/getDashboardBacklinks`; Audit1Tests | Needs DataForSEO |
| Get dashboard emerging queries | See rising search words | Works with Google Search Console (fake) | `dashboard/getDashboardEmergingQueries`; AuditFlowTests (connected) | A rising word in the list was not checked |
| Get dashboard link activity | See new linking sites | Sample | `dashboard/getDashboardLinkActivity`; Audit1Tests | Needs DataForSEO |

### Units

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get distance unit | See km or miles | Works | `distance-unit/getDistanceUnit`; Audit1Tests |  |
| Set distance unit | Choose km or miles | Works | `distance-unit/setDistanceUnit`; Audit1Tests |  |

### Domain research

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get domain overview | See a site's search traffic | Sample | `domain/getDomainOverview`; Audit1Tests | Needs DataForSEO |
| Get domain keyword suggestions | See words a site ranks for | Sample | `domain/getDomainKeywordSuggestions`; Audit1Tests | Needs DataForSEO |
| Get domain keywords page | Page through those words | Sample | `domain/getDomainKeywordsPage`; Audit1Tests | Needs DataForSEO |
| Get domain pages page | See a site's best pages | Sample | `domain/getDomainPagesPage`; Audit1Tests | Needs DataForSEO |

### Sharing and accounts

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get embed link | Get the embed link | Works | `embeds/getEmbedLink`; Audit1Tests |  |
| Set embed link | Turn embedding on or off | Works | `embeds/setEmbedLink`; Audit1Tests |  |
| Get every app account | Hosted account check | Off on purpose | `everyApp/getEveryAppAccount`; Audit1Tests | Always nothing |

### Google Analytics connection

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get ga4connection | See the Analytics connection | Works | `ga4/getGa4Connection`; Audit1Tests | Only "not connected" was checked |
| List ga4properties | Pick a property | Works with Google Analytics (fake) | `ga4/listGa4Properties`; ConnectionTests |  |
| Set ga4property | Connect the property | Works with Google Analytics (fake) | `ga4/setGa4Property`; ConnectionTests |  |
| Disconnect ga4 | Disconnect Analytics | Works | `ga4/disconnectGa4`; Audit1Tests | Only with nothing connected |
| Start ga4link | Sign in to Google for Analytics | Works with Google sign-in (fake) | `ga4/startGa4Link`; ConnectionTests | Needs a Google client; without one: 424 |

### Google Maps

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get local map copyright | Map credit line | Works with Google map pictures (fake) | `google-maps/getLocalMapCopyright`; AuditFlowTests | The page only asks when a Google Maps key is set; without one: 424 |

### Google accounts and Search Console

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get google account removal impact | See what removing a Google account affects | Works with Google sign-in (fake) | `googleAccounts/getGoogleAccountRemovalImpact`; ConnectionTests |  |
| Remove google account | Remove a Google account | Works with Google sign-in (fake) | `googleAccounts/removeGoogleAccount`; ConnectionTests |  |
| Get gsc grant status | See whether Google access was given | Works | `gsc/getGscGrantStatus`; Audit1Tests | Only "not connected" was checked |
| Get gsc connection | See the Search Console connection | Works with Google Search Console (fake) | `gsc/getGscConnection`; ConnectionTests |  |
| List gsc sites | Pick a site | Works with Google Search Console (fake) | `gsc/listGscSites`; ConnectionTests |  |
| Set gsc site | Connect the site | Works with Google Search Console (fake) | `gsc/setGscSite`; ConnectionTests |  |
| Disconnect gsc | Disconnect Search Console | Works with Google Search Console (fake) | `gsc/disconnectGsc`; AuditFlowTests |  |
| Start gsc link | Sign in to Google for Search Console | Works with Google sign-in (fake) | `gsc/startGscLink`; ConnectionTests | Needs a Google client; without one: 424 |

### IndexNow

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Get index now setup | See the key to publish | Works | `indexnow/getIndexNowSetup`; Audit1Tests |  |
| Check index now key files | Check the key file is on the website | Not called | `indexnow/checkIndexNowKeyFiles`; AuditFlowIndexNowTests saw only "unreachable" | The found, missing and wrong answers need the project's real website over https |
| Set up index now | Make the key | Works | `indexnow/setUpIndexNow`; AuditFlowIndexNowTests |  |
| Submit index now urls | Tell search engines pages changed | Works with IndexNow (fake) | `indexnow/submitIndexNowUrls`; AuditFlowIndexNowTests; refusal in BingTests | No key needed beyond the site's own |

### Keywords

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Research keywords | Find keyword ideas with volumes | Sample | `keywords/researchKeywords`; Audit1Tests | Needs DataForSEO |
| Save keywords | Save keywords to a list | Works | `keywords/saveKeywords`; Audit1Tests |  |
| Get saved keywords | See the saved list | Works | `keywords/getSavedKeywords`; Audit1Tests |  |
| Export saved keywords | Download the saved list | Works | `keywords/exportSavedKeywords`; Audit1Tests |  |
| Update saved keyword tags | Tag saved keywords | Works | `keywords/updateSavedKeywordTags`; Audit1Tests |  |

### Saved keywords and ideas

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Rename a keyword tag | Changes the name or colour of a tag | Works | `SavedKeywords.cs:150`; Audit2Tests | |
| Delete a keyword tag | Removes a tag | Works | `SavedKeywords.cs:163`; Audit2Tests: "in use" answer, 409 | |
| Remove saved keywords | Deletes keywords from the saved list | Works | `SavedKeywords.cs:111`; Audit2Tests | |
| Refresh saved keyword numbers | Updates search volume for saved keywords | Sample | `SavedKeywords.cs:115`; sample run. No keys: 502 with "Add your DataForSEO API key" | Real numbers need DataForSEO |
| Check how one keyword ranks in search | Looks up the top results for a keyword | Sample | `Keywords.cs:106`; sample run. No keys: 502 | Real results need DataForSEO |
| See keyword ideas | Sees ideas from the site's search data | Works with Google Search Console (fake) | `KeywordSuggestions.cs:18`; `ConnectionTests.cs:97` | Without Search Console only the "Generate" button is offered |
| Generate keyword ideas | Asks the AI for ideas from the website | Sample | `KeywordSuggestions.cs:41`; sample run. No AI key: 424 `AUTH_CONFIG_MISSING`, shown by `AuthErrorCard` | Real AI answers not tested |

### Speed reports

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Read a Lighthouse audit's issues | Sees the speed and quality problems of one audited page | Works with Google PageSpeed (fake) | `Lighthouse.cs:22`; AuditFlowTests (result of a finished check) | Needs a Google key or DataForSEO |
| Export a Lighthouse audit's issues | Downloads those problems | Works with Google PageSpeed (fake) | `Lighthouse.cs:29`; AuditFlowTests (all three download kinds) | Needs a Google key or DataForSEO |

### Local search (Google Maps)

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| List local places being tracked | Sees the Google Maps places it watches | Works | `LocalSeo.cs:53` | |
| Look up a business on Google Maps | Searches for their listing | Sample | `LocalSeo.cs:56`; sample run. No keys: 502 | Real listings need DataForSEO |
| Add a local place to track | Saves a place, its keywords and grid | Sample | `LocalSeo.cs:74`. Needs a listing from the lookup. No keys: 400 | Depends on the lookup |
| Open one tracked place | Sees its settings | Works | `LocalSeo.cs:93`. No keys: 400 "not found" | |
| Change a place's keywords | Edits the keyword list | Works | `LocalSeo.cs:121` | |
| Change a place's area and schedule | Edits grid size and how often to check | Works | `LocalSeo.cs:134`; the schedule change is read back | |
| Check whether local checks are paused | Sees the pause state | Works | `LocalSeo.cs:152`. Always "not paused"; pausing is not built | |
| Delete a tracked place | Removes a place | Works | `LocalSeo.cs:156`. Fixed: says why it cannot delete during a check; the page shows that reason | |
| Start a local rank check | Runs a check of the grid | Sample | `LocalSeo.cs:164`; the check is run in the test | Real check needs DataForSEO |
| Look at one local check's results | Sees one scan | Sample | `LocalSeo.cs:177`; scan id read after the check runs | Sample data |

### AI app connections (MCP)

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| See an AI app's permission request | Reads what an app asks to access | Works | `OAuth.cs:255`; AiAppTests (the test plays the AI app) | No real AI app was connected |
| See the consent prompt | Reads the prompt text | Works without keys | `OAuth.cs:262` returns nothing; `web/src/routes/_authenticated.oauth-consent.tsx:94-115,172` treats that as "no prompt" | |
| List connected AI apps | Sees which apps are connected | Works | `OAuth.cs:267`. Empty when none are connected | Populated list not seen |
| Disconnect an AI app | Removes an app's access | Works | `OAuth.cs:282`; AiAppTests | No real AI app was connected |

### Notifications

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Mark notifications as read | Clears the unread dot | Works | `Notifications.cs:38`; AiAppTests |  |
| See notification status | Sees if anything is unread | Works | `Notifications.cs:23` | |
| List notifications | Reads the notification list | Works | `Notifications.cs:26` | |

### First steps

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| See the first-steps answers | Reads the onboarding answers | Works | `Settings.cs:64`; saved answer read back | |
| Check if the first AI app is connected | Onboarding waits for this | Works | `OAuth.cs:272`. Returns nothing until an app connects, by design | |
| Save the first-steps answers | Saves the onboarding answers | Works | `Settings.cs:76` | |
| Hide the Search Console nudge | Dismisses the prompt | Works | `Settings.cs:89` | |
| Hide the sidebar notice | Dismisses the notice | Works | `Settings.cs:98` | |

### Organization and team

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| See the organization | Sees the organization name and role | Works | `Team.cs:18` | |
| See the team | Sees members and their roles | Works | `Team.cs:31`; two members after the invitation | |
| Switch organization | Moves to another organization | Works | `Team.cs:52`. Only the own organization was tested | |
| Switch to a project's organization | Moves to the organization of a project | Works | `Team.cs:59` | |
| Invite a team member | Sends an invitation | Works | `Team.cs:80`. The invitee signs up and accepts through `/api/auth/organization/accept-invitation`. The email was not checked | Email delivery not checked |
| Change a member's project access | Decides which projects a member sees | Works without keys | `Team.cs:105`; the member is the invited second user | |
| Hand over ownership | Makes another person the owner | Works without keys | `Team.cs:119`; run last, the owner loses rights afterwards | |

### Stripe, places and product updates

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Show a stripe login | Opens the Stripe Projects sign-in | Off on purpose | `Hosted.cs:86` returns nothing; a stub | |
| Find a place for a search | Picks a city or region for rank checks | Sample | `Places.cs:25`. Sample places; "London" gives none | Real places need DataForSEO |
| Load places for a country | Warms the place list | Sample | `Places.cs:28`. No keys: 502 | Real places need DataForSEO |
| Turn on product updates | Records the opt-in | Works | `Settings.cs:58` | |

### Project context

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| See the project context | Reads business overview and goals | Works | `ProjectContext.cs:37` | |
| Save the current goal | Saves the goal | Works | `ProjectContext.cs:54` | |
| Update the project context | Changes a section | Works | `ProjectContext.cs:62`. One change per item | |

### Projects

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| List projects | Sees all projects | Works | `Projects.cs:23` | |
| Create a project | Adds a project | Works | `Projects.cs:36` | |
| Edit a project | Changes its name, brand or domain | Works | `Projects.cs:51` | |
| Save the website for onboarding | Saves domain and location | Works | `Projects.cs:64` | |
| Archive a project | Moves it out of the list | Works | `Projects.cs:83` | |
| List archived projects | Sees archived projects | Works | `Projects.cs:94` | |
| Restore a project | Brings it back | Works | `Projects.cs:98` | |
| Delete an archived project | Removes it for good | Works | `Projects.cs:108` | Permanent |
| See who can access a project | Reads a project's access | Works | `Projects.cs:116` | |
| Remember the last project | Opens it next time | Works | `Projects.cs:120` | |
| Save the website setup | Saves the site's details and competitors | Works | `ProjectWebsite.cs:19` | |

### Rank tracking

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| List rank tracking setups | Sees each tracked site and location | Works | `RankTracking.cs:42` | |
| Summarise rank tracking | Sees a short summary for each setup | Works | `RankTracking.cs:46` | |
| Check whether rank checks are paused | Sees the pause state | Works | `RankTracking.cs:61`. Always "not paused" | |
| Create a rank tracking setup | Starts tracking a site | Works | `RankTracking.cs:64` | |
| Change a rank tracking setup | Edits domain, location or devices | Works | `RankTracking.cs:102` | |
| Run a rank check now | Checks all keyword positions now | Sample | `RankTracking.cs:119`; the queued check is run to the end in the test | Real check needs DataForSEO |
| See the latest rank results | Sees each keyword's position | Sample | `RankTracking.cs:280`; two rows | Positions and volumes are sample data |
| See the latest rank run | Sees whether a check finished | Works | `RankTracking.cs:263`; status changes from running to completed | |
| Preview the cost of a check | Sees the price before running | Works | `RankTracking.cs:253` | |
| Estimate the cost of a check | Sees the estimated credits | Works | `RankTracking.cs:239` | |
| Add keywords to track | Adds keywords and starts a check | Works | `RankTracking.cs:146` | |
| Remove tracked keywords | Stops tracking keywords | Works | `RankTracking.cs:183` | |
| Pin tracked keywords | Keeps keywords at the top | Works | `RankTracking.cs:193` | |
| Refresh keyword numbers | Updates volume and difficulty | Sample | `RankTracking.cs:203`. No keys: 502 | Real numbers need DataForSEO |
| Keyword position history | Sees one keyword over time | Sample | `RankTracking.cs:308`; two rows | Positions are sample data |
| Ranking trend | Sees the average position over time | Works | `RankTracking.cs:319`; AuditFlowRankTests (numbers per day, oldest first, not found and not checked) |  |
| Ranking position grid | Sees positions over many checks | Works | `RankTracking.cs:330`; AuditFlowRankTests (newest check first, not found and not checked) |  |

### Reports

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| List reports | Sees saved reports | Works | `Reports.cs:45`; the saved report is in the list | |
| Open a report | Reads one report | Works | `Reports.cs:48`; title and sharing state read back | |
| Share a report | Makes a public link | Works | `Reports.cs:51`; the report gets a share token | |
| Stop sharing a report | Removes the public link | Works | `Reports.cs:62`; the share token is cleared | |
| Delete a report | Removes a report | Works | `Reports.cs:69`; later reads give not found (404) | |
| List report templates | Sees saved templates | Works | `Reports.cs:153` | |
| Save a report template | Saves a template | Works | `Reports.cs:163` | |
| Delete a report template | Removes a template | Works | `Reports.cs:191`; gone from the list afterwards | |

### Search performance

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Search performance report | Sees clicks and impressions | Works with Google Search Console (fake) | `SearchPerformance.cs:90`; `ConnectionTests.cs:80-89`. Without Search Console: `connected: false` only | |
| Top opportunities | Sees pages and queries to improve | Works with Google Search Console (fake) | `SearchPerformance.cs:107`; `ConnectionTests.cs:87` | As above |
| Search performance table | Sees every query and page | Works with Google Search Console (fake) | `SearchPerformance.cs:120`; `ConnectionTests.cs:93` | As above |
| Export the table | Downloads the table | Works with Google Search Console (fake) | `SearchPerformance.cs:142`; `ConnectionTests.cs:95`. Without Search Console: 424 `gsc_not_connected` | |
| Biggest changes | Sees gained and lost queries | Works with Google Search Console (fake) | `SearchPerformance.cs:149`; `ConnectionTests.cs:90` | As above |
| Detail for one query or page | Sees one row in depth | Works with Google Search Console (fake) | `SearchPerformance.cs:162`; `ConnectionTests.cs:94` | As above |

### Terms and Wrapped

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| Accept terms update | Records acceptance | Works | `Settings.cs:54` | |
| See Wrapped summary | Sees the yearly-style summary | Works without keys | `Wrapped.cs:158`. Empty for a new project; `web/src/client/features/wrapped/WrappedPage.tsx:108-109` shows a connect card for that case | |
| See Wrapped popup | Sees the summary popup | Works without keys | `Wrapped.cs:166`. Nothing for a new project; `WrappedPopup.tsx:73` shows nothing | |
| Mark Wrapped as seen | Hides the popup | Works | `Wrapped.cs:150` | |

### PostHog, Plausible and Umami

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| List PostHog projects | Picks a PostHog project | Works with PostHog (fake) | `Analytics.cs:94`; `ConnectionTests.cs:157` | Audit2Tests' own fake gives "site_not_found"; the status is checked, not the list |
| See PostHog connection | Sees the PostHog connection | Works with PostHog (fake) | `Analytics.cs:87`; `ConnectionTests.cs:172` | |
| Connect PostHog | Saves the PostHog project | Works with PostHog (fake) | `Analytics.cs:101`; `ConnectionTests.cs:158` | Same thin fake in Audit2Tests |
| Disconnect PostHog | Removes the PostHog connection | Works with PostHog (fake) | `Analytics.cs:90`; ConnectionTests |  |
| See Plausible connection | Sees the Plausible connection | Works with Plausible (fake) | `Analytics.cs:89`; `ConnectionTests.cs:152-155` | |
| Connect Plausible | Saves the Plausible site | Works with Plausible (fake) | `Analytics.cs:120`; `ConnectionTests.cs:152-155` | |
| Disconnect Plausible | Removes the Plausible connection | Works with Plausible (fake) | `Analytics.cs:92`; `ConnectionTests.cs` | |
| See Umami connection | Sees the Umami connection | Works with Umami (fake) | `Analytics.cs:88`; `ConnectionTests.cs:161` | |
| List Umami websites | Picks a site from Umami | Works with Umami (fake) | `Analytics.cs:107`; `ConnectionTests.cs:160` | |
| Connect Umami | Saves the Umami site | Works with Umami (fake) | `Analytics.cs:114`; `ConnectionTests.cs:161` | |
| Disconnect Umami | Removes the Umami connection | Works with Umami (fake) | `Analytics.cs:91`; `ConnectionTests.cs` | |

### Old workspace merge

| What it does | What a user does with it | Status | Evidence | Problem |
|---|---|---|---|---|
| See workspace merge status | Checks for old workspaces | Off on purpose | `Settings.cs:116` always says 0 | Merge is not needed any more |
| Merge old workspaces | Merges old workspaces | Off on purpose | `Settings.cs:118` always says 0 | Same |
