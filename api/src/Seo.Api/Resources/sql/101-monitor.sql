create table if not exists monitor_sites (
  project_id text primary key references projects(id) on delete cascade,
  state text not null default 'unknown',
  failures int not null default 0,
  since timestamptz,
  checked_at timestamptz,
  status_code int,
  ms int,
  message text,
  noindex boolean not null default false,
  robots_blocked boolean not null default false,
  daily_at timestamptz,
  ssl_expires timestamptz,
  ssl_warned int,
  domain_expires timestamptz,
  domain_manual boolean not null default false,
  domain_warned int
);
create table if not exists monitor_checks (
  project_id text not null references monitor_sites(project_id) on delete cascade,
  at timestamptz not null default now(),
  ok boolean not null,
  ms int
);
create index if not exists monitor_checks_project on monitor_checks (project_id, at);
create table if not exists monitor_events (
  id bigint generated always as identity primary key,
  project_id text not null references monitor_sites(project_id) on delete cascade,
  at timestamptz not null default now(),
  text text not null
);
create index if not exists monitor_events_project on monitor_events (project_id, id desc);
