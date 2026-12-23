-- Links to a project's own website, from Bing and from uploaded exports, and what was sent to IndexNow.
create table if not exists bing_links (
  project_id text not null references projects(id) on delete cascade, origin text not null, key text not null,
  source text not null, target text not null, anchor text not null, pages int,
  first_seen timestamptz not null, last_seen timestamptz not null, primary key (project_id, origin, key));
-- One row per look, so that "new" and "lost" compare with the look before.
create table if not exists bing_looks (
  id bigint generated always as identity primary key, project_id text not null references projects(id) on delete cascade,
  origin text not null, complete boolean not null, found int not null, created_at timestamptz not null);
create index if not exists bing_looks_project on bing_looks (project_id, origin, created_at desc);
create table if not exists indexnow_log (
  id bigint generated always as identity primary key, project_id text not null references projects(id) on delete cascade,
  host text not null, url_count int not null, urls text not null, ok boolean not null, message text not null, created_at timestamptz not null default now());
create index if not exists indexnow_log_project on indexnow_log (project_id, id desc);
