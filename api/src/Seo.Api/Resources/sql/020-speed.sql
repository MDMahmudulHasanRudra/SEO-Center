-- One row per speed test of one page on one kind of device.
create table if not exists speed_runs (
  id text primary key, project_id text not null references projects(id) on delete cascade, url text not null, strategy text not null,
  status text not null, source text not null, error text, performance int, accessibility int, best_practices int, seo int, report text,
  created_at timestamptz not null default now());
create index if not exists speed_runs_page on speed_runs (project_id, url, strategy, created_at desc);
