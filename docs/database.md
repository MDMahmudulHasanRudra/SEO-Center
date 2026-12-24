# Database

SEO Center stores everything in one PostgreSQL database (PostgreSQL 17 in Docker). The schema is written as plain SQL, not as migrations. The server creates the tables on first start and then runs small SQL files on every start. This page lists the tables by area, shows how they relate, explains how a schema change is made, and lists which tables hold personal data or secrets.

## How the schema is created and changed

Start-up runs `api/src/Seo.Api/Data/SchemaInstaller.cs`:

1. If the table `projects` does not exist, the database is empty. The server runs `Resources/schema.sql` (a full dump) in one transaction.
2. Then, on every start, the server runs `Resources/extra.sql` and then every file in `Resources/sql/` in name order.

Files in `Resources/sql/` are named `NNN-name.sql`. The existing ones are `Resources/sql/001-integrations.sql`, `Resources/sql/020-speed.sql`, `Resources/sql/040-bing.sql`, `Resources/sql/060-free-ranks.sql`, `Resources/sql/100-alerts.sql`, `Resources/sql/101-monitor.sql` and `Resources/sql/120-app-address.sql`, all in `api/src/Seo.Api/`. A new file uses the next free number. Each file must be safe to run again, so use `create table if not exists`, `add column if not exists` and similar.

To add a table:

1. Create `api/src/Seo.Api/Resources/sql/NNN-name.sql` with `create table if not exists ...`.
2. Do not add an entity class. The code reads and writes it with raw SQL: `db.Database.SqlQuery<T>($"... as \"Name\"")` (quoted PascalCase aliases) and `db.Database.ExecuteSqlAsync($"...")`.
3. Do not edit `schema.sql`. It runs only on an empty database.

`db/schema.sql` at the repository root is identical to `api/src/Seo.Api/Resources/schema.sql`. Nothing in this repository reads it.

## Tables by area

The tables below are the ones created in `schema.sql`, `extra.sql` and `Resources/sql/`. The "Important columns" column names only the columns a reader is most likely to need.

### Accounts, sessions and access

| Table | Purpose | Important columns |
| --- | --- | --- |
| `user` | A person who can sign in | `id`, `email`, `name`, `last_active_organization_id`, `last_project_id`, `analytics_opted_out` |
| `account` | Sign-in records. Password hash for email sign-in; Google account tokens for connected Google products | `provider_id`, `user_id`, `password` (hash), `access_token`, `refresh_token` (sealed) |
| `session` | One row per signed-in browser | `token` (SHA-256 of the cookie value), `user_id`, `expires_at`, `active_organization_id`, `ip_address`, `user_agent` |
| `verification` | Short-lived values, such as the state of a Google connection | `identifier`, `value`, `expires_at` |
| `organization` | The workspace that owns projects and members | `id`, `name`, `slug` |
| `member` | A person's role in an organization | `organization_id`, `user_id`, `role` (`owner`, `admin` or `member`) |
| `member_projects` | Which projects a `member` may open | `member_id`, `project_id` |
| `invitation` | An invitation link, valid 7 days | `organization_id`, `email`, `role`, `status`, `expires_at`, `inviter_id` |
| `invitation_projects` | Projects an invitation grants | `invitation_id`, `project_id` |
| `apikey` | API keys for AI clients (`/mcp`). Only the hash is kept | `key` (SHA-256), `start`, `prefix`, `reference_id` (user), `enabled`, `expires_at`, `metadata` (organization) |
| `oauth_clients`, `oauth_grants`, `oauth_codes`, `oauth_tokens` | OAuth for AI clients: registered apps, grants, one-time codes and tokens. Codes and tokens are hashed | `secret_hash`, `hash`, `expires_at`, `grant_id` |
| `user_onboarding_answers` | Answers from the first-run questions, and dismissed tips | `user_id`, `organization_id`, `interested_features`, `completed_at` |
| `organization_activation_state`, `project_activation_state`, `dashboard_step_dismissals` | Which first-run steps were done or hidden | `organization_id` or `project_id`, `*_at` columns |
| `guest_accounts` | Guest access records. Not used by the feature code read for this page | `user_id`, `ip_hash` |
| `user_signup_campaigns` | Sign-up source records. Not used by the feature code read for this page | `user_id` |
| `account_deletion_requests` | Requests to delete a user's account | `user_id`, `requested_at`, `delete_after` |
| `app_addresses` | The address each person last used, so scheduled mail links to the right place | `user_id`, `url`, `updated_at` |

### Projects and what is saved in them

| Table | Purpose | Important columns |
| --- | --- | --- |
| `projects` | One project per website | `id`, `organization_id`, `name`, `domain`, `archived_at`, `location_code`, `language_code`, `brand_name`, `analytics_provider`, `indexnow_key` |
| `project_competitors` | Competitor domains of a project | `project_id`, `domain`, `name` |
| `project_context_sections` | Notes the assistant reads about the business | `project_id`, `key`, `content` |
| `project_key_pages` | Important pages and their roles | `project_id`, `url`, `role`, `topic` |
| `project_research_log` | Dated notes in a project's research log | `project_id`, `entry_date`, `summary` |
| `project_embeds` | Read-only embed links | `project_id`, `token` (the link key) |
| `saved_keywords`, `saved_keyword_tags`, `saved_keyword_tag_assignments` | Keywords kept in a project, with tags | `project_id`, `keyword`, `location_code`, `language_code` |
| `keyword_metrics` | Cached keyword volumes and difficulty | `project_id`, `keyword`, `search_volume`, `keyword_difficulty`, `fetched_at` |
| `reports` | Saved reports | `project_id`, `title`, `html`, `share_token`, `shared_at` |
| `report_templates` | Templates for new reports (up to 10 per project) | `project_id`, `name`, `instructions` |
| `agent_threads` | Chat threads with the AI assistant | `project_id`, `user_id`, `title`, `suggested_question` |
| `agent_turns` | Questions, answers and status inside a thread | `thread_id`, `position`, `question`, `answer`, `status`, `rating` |
| `sam_sessions` | Chat sessions table. Not used by the feature code read for this page | `project_id`, `user_id` |

### Rank tracking and free ranks

| Table | Purpose | Important columns |
| --- | --- | --- |
| `rank_tracking_configs` | A tracker for one domain and location | `project_id`, `domain`, `location_code`, `language_code`, `devices`, `schedule_interval`, `next_check_at` |
| `rank_tracking_keywords` | Keywords a tracker follows | `config_id`, `keyword`, `match_case`, `pinned_at` |
| `rank_check_runs` | One check of a tracker | `config_id`, `status`, `keywords_total`, `keywords_checked`, `error_message` |
| `rank_snapshots` | Position of one keyword in one check | `run_id`, `tracking_keyword_id`, `position`, `url`, `serp_features`, `checked_at` |
| `free_rank_keywords` | Keywords followed from Search Console (free rankings) | `project_id`, `keyword`, `page` |
| `free_rank_days` | Position, clicks and impressions of a keyword on a day | `keyword_id`, `day`, `position`, `clicks`, `impressions` |
| `free_rank_sync` | State of the daily sync per project | `project_id`, `synced_at`, `running_since`, `error` |
| `free_rank_checks` | Live Google checks of a keyword (SerpApi) | `keyword_id`, `checked_at`, `position`, `url` |
| `serpapi_usage` | Live checks used in each month, against the monthly limit | `month`, `used` |

### Site audit

| Table | Purpose | Important columns |
| --- | --- | --- |
| `audits` | One site audit run | `project_id`, `start_url`, `status`, `pages_total`, `pages_crawled`, `current_phase`, `error_code`, `trigger`, `scheduled_for` |
| `audit_pages` | One row per page found | `audit_id`, `url`, `status_code`, `title`, `meta_description`, `h1_count`, `word_count`, `is_indexable`, `response_time_ms`, `crawl_depth` |
| `audit_issues` | Problems found on a page | `audit_id`, `page_id`, `page_url`, `issue_type`, `severity`, `details_json` |
| `audit_lighthouse_results` | Lighthouse scores of a page | `audit_id`, `page_id`, `strategy`, `performance_score`, `seo_score`, `lcp_ms` |
| `audit_schedules` | Repeat audits of a project | `project_id`, `schedule_interval`, `next_run_at`, `start_url`, `max_pages` |
| `audit_frontier` | Pages a running audit still has to visit. Emptied when the audit ends | `audit_id`, `url`, `depth`, `done` |
| `audit_links` | Links found on each page of an audit | `audit_id`, `page_id`, `url`, `targets` |

### AI visibility

| Table | Purpose | Important columns |
| --- | --- | --- |
| `ai_trackers` | Settings of one AI visibility tracker: which engines to ask | `project_id`, `chatgpt`, `gemini`, `google_ai_overview`, `google_ai_mode`, `claude`, `perplexity`, `location_code`, `schedule_interval`, `next_check_at` |
| `ai_prompts` | Questions asked to the engines | `tracker_id`, `topic`, `text`, `paused`, `archived` |
| `ai_runs` | One run of a tracker | `tracker_id`, `project_id`, `trigger`, `status`, `completed_at` |
| `ai_observations` | One answer from one engine to one prompt | `run_id`, `prompt_id`, `engine`, `status`, `answer_markdown`, `error` |
| `ai_sources` | Web sources an answer cites | `observation_id`, `url`, `domain`, `title`, `position` |
| `ai_matches` | Brands mentioned in an answer, and whether they are yours | `observation_id`, `name`, `domain`, `own`, `mentioned`, `cited` |

### Local SEO

| Table | Purpose | Important columns |
| --- | --- | --- |
| `local_rank_trackers` | A business and its grid of points | `project_id`, `title`, `address`, `place_id`, `latitude`, `longitude`, `grid_size`, `spacing_km`, `schedule_interval` |
| `local_rank_keywords` | Keywords of a local tracker | `tracker_id`, `keyword`, `archived_at` |
| `local_rank_checks` | One check of a local tracker | `project_id`, `tracker_id`, `status`, `trigger`, `completed_at` |
| `local_rank_scans` | One keyword's scan inside a check | `check_id`, `keyword_id`, `status` |
| `local_rank_points` | Each grid point of a scan, with its rank | `scan_id`, `row`, `col`, `latitude`, `longitude`, `rank` |
| `local_rank_results` | Rank of a business at a grid point | `point_id`, `business_id`, `rank` |
| `local_rank_businesses` | Businesses found by a scan | `scan_id`, `title`, `place_id`, `address`, `rating` |

### Search performance, analytics and other connections

| Table | Purpose | Important columns |
| --- | --- | --- |
| `gsc_connections` | The Search Console property of a project | `project_id`, `site_url`, `connected_by_user_id`, `connected_account_email`, `gsc_account_id` |
| `ga4_connections` | The Google Analytics property of a project | `project_id`, `property_id`, `property_display_name`, `property_time_zone`, `connected_account_email` |
| `analytics_key_connections` | Plausible, Umami and PostHog connections | `project_id`, `provider`, `host`, `encrypted_api_key` (sealed), `api_key_hint`, `site_id` |
| `search_notification_state` | Last search-change alert per connection | `connection_id`, `end_date`, `decline`, `last_win` |
| `bing_links` | Links to the project's site found by Bing | `project_id`, `origin`, `source`, `target`, `anchor`, `first_seen`, `last_seen` |
| `bing_looks` | Each Bing lookup and how many links it found | `project_id`, `origin`, `complete`, `found`, `created_at` |
| `indexnow_log` | Each IndexNow submission and its result | `project_id`, `host`, `url_count`, `ok`, `message` |
| `backlink_snapshots` | Backlink numbers of a domain on a day | `project_id`, `domain`, `backlinks`, `referring_domains`, `captured_at` |
| `speed_runs` | Page speed tests | `project_id`, `url`, `strategy`, `status`, `performance`, `seo`, `report` |
| `crawler_credentials` | Signed access given to a crawler of a site | `project_id`, `host`, `signature_input`, `signature` (sealed), `expires_at` |

### Monitor and alerts

| Table | Purpose | Important columns |
| --- | --- | --- |
| `monitor_sites` | The site monitor's current state for each project | `project_id`, `state`, `failures`, `checked_at`, `status_code`, `ssl_expires`, `domain_expires` |
| `monitor_checks` | Results of the monitor's checks, kept for a limited number of days | `project_id`, `at` |
| `monitor_events` | Changes of state (down, back up and similar), kept 90 days | `project_id`, `at`, `text` |
| `alert_routes` | Which person gets which alert kind on which channel | `project_id`, `user_id`, `channel`, `kinds` |
| `alert_log` | Each alert sent or skipped, and its status | `project_id`, `channel`, `kind`, `title`, `status`, `created_at` |
| `notifications`, `notification_reads` | In-app notices and who has read them | `project_id`, `kind`, `created_at` |
| `weekly_report_sends` | Which weekly reports were sent | `user_id`, `week_start`, `project_id`, `status` |

### Cache, files, settings, costs and jobs

| Table | Purpose | Important columns |
| --- | --- | --- |
| `app_settings` | Keys and other settings saved on the Integrations page | `key`, `value` (sealed), `hint`, `updated_by` |
| `integration_checks` | Results of the connection tests, kept 90 days | `integration`, `ok`, `message` |
| `app_cache` | Cached answers from outside services, with an expiry | `key`, `value`, `expires_at` |
| `data_refresh_claims` | Lets one caller refresh a cached item at a time | `key`, `organization_id`, `token`, `next_attempt_at` |
| `stored_files` | Larger files: Lighthouse reports, logos, exports | `key`, `content`, `content_type` |
| `provider_costs` | What each paid lookup cost, for the Data spend page | `organization_id`, `project_id`, `provider`, `operation`, `usd`, `created_at` |
| `telemetry_state` | Defined in the database, but nothing in the code read for this page writes it | `install_id`, `last_version` |
| `every_app_transfers`, `every_app_transfer_users`, `stripe_projects_grant`, `stripe_projects_resource`, `billing_customer_status` | Records for plans, payments and outside gateways. This install has none of these, so nothing writes them | |
| `hangfire` tables | Job queue and history. Created by Hangfire, not by these files | |

## Diagram of the main tables

The diagram shows the main relations only. Column lists are in the tables above.

```mermaid
erDiagram
  organization ||--o{ member : "has"
  user ||--o{ member : "joins"
  user ||--o{ session : "signs in"
  user ||--o{ account : "has"
  organization ||--o{ projects : "owns"
  member ||--o{ member_projects : "may open"
  projects ||--o{ member_projects : "opened by"
  organization ||--o{ invitation : "sends"
  invitation ||--o{ invitation_projects : "grants"
  projects ||--o{ saved_keywords : "keeps"
  projects ||--o{ reports : "has"
  projects ||--o{ rank_tracking_configs : "tracks"
  rank_tracking_configs ||--o{ rank_tracking_keywords : "follows"
  rank_tracking_configs ||--o{ rank_check_runs : "runs"
  rank_check_runs ||--o{ rank_snapshots : "records"
  projects ||--o{ audits : "audited by"
  audits ||--o{ audit_pages : "finds"
  audits ||--o{ audit_issues : "reports"
  projects ||--o{ gsc_connections : "connects"
  projects ||--o{ ga4_connections : "connects"
  projects ||--o{ ai_trackers : "tracks"
  ai_trackers ||--o{ ai_prompts : "asks"
  ai_trackers ||--o{ ai_runs : "runs"
  projects ||--o{ agent_threads : "chats in"
  agent_threads ||--o{ agent_turns : "has"
```

## Personal data and secrets

Personal data (names, email addresses, network details, what people wrote):

- `user` (name, email), `session` (IP address, browser), `account` (password hash, Google account tokens), `member`, `invitation` (email address).
- `gsc_connections`, `ga4_connections` (email of the connected Google account).
- `user_onboarding_answers` (answers about the person's work), `app_addresses` (last address used).
- `agent_threads`, `agent_turns` (questions and answers in the assistant), `reports` (report content), `saved_keywords`, `project_context_sections` and `project_research_log` (notes about the business).
- `monitor_checks` and `monitor_events` (site checks and their times). `alert_log` (alerts and where they went).

Secrets:

- `app_settings.value`, `analytics_key_connections.encrypted_api_key`, `crawler_credentials.signature` and `signature_input`, and the tokens in `account`: sealed with ASP.NET Data Protection. Opening them needs the key folder (see [architecture.md](architecture.md#how-keys-are-stored)).
- `account.password` (hash), `apikey.key`, `session.token`, `oauth_clients.secret_hash`, `oauth_codes.hash`, `oauth_tokens.hash`: hashes. The plain value is shown once when created and is not stored.
- `reports.share_token` and `project_embeds.token`: plain values. Anyone with the link can open the report or embed, so treat them like passwords.

Back up the database and the key folder together. Without the key folder, the sealed values cannot be opened. The backup scripts do both; see [backup-restore.md](backup-restore.md).
