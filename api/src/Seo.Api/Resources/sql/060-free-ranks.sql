-- The free Rankings page: Search Console positions and optional live checks. Kept apart from the paid rank snapshots.
create table if not exists free_rank_keywords (
  id text primary key, project_id text not null references projects(id) on delete cascade, keyword text not null,
  page text, history boolean not null default false, created_at timestamptz not null default now(), unique (project_id, keyword));
-- A day without a row means Google did not report the site for that search.
create table if not exists free_rank_days (
  keyword_id text not null references free_rank_keywords(id) on delete cascade, day date not null,
  position double precision not null, clicks int not null, impressions int not null, primary key (keyword_id, day));
create table if not exists free_rank_sync (
  project_id text primary key references projects(id) on delete cascade, site_url text not null default '', country text not null default '',
  synced_at timestamptz, running_since timestamptz, day date, error text);
create table if not exists free_rank_checks (
  id bigint generated always as identity primary key, keyword_id text not null references free_rank_keywords(id) on delete cascade,
  checked_at timestamptz not null default now(), country text not null, place text, device text not null, pages int not null, position int, url text, title text);
create index if not exists free_rank_checks_latest on free_rank_checks (keyword_id, id desc);
-- The key is for the whole server, so its monthly count is too.
create table if not exists serpapi_usage (month text primary key, used int not null);
