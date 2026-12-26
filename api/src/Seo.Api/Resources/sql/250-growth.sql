-- What the daily improvements have already told or checked, so nothing is said twice.
-- kind: falling (an alert was given), inspect (detail = why Google does not have the page; null = it does).
create table if not exists growth_seen (
  project_id text not null references projects(id) on delete cascade,
  kind text not null,
  url text not null,
  first_at timestamptz not null default now(),
  at timestamptz not null default now(),
  detail text,
  primary key (project_id, kind, url)
);
