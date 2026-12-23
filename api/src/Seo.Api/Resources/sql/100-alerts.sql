-- Where alerts go: one row per project and channel. For email each person has their own row (it mails them).
create table if not exists alert_routes (
  project_id text not null references projects(id) on delete cascade,
  channel text not null,
  user_id text not null references "user"(id) on delete cascade,
  kinds text not null,
  primary key (project_id, channel, user_id)
);
create table if not exists alert_log (
  id bigint generated always as identity primary key,
  project_id text not null references projects(id) on delete cascade,
  channel text not null,
  kind text not null,
  title text not null,
  body text not null,
  url text,
  status text not null,
  error text,
  created_at timestamptz not null default now()
);
create index if not exists alert_log_project on alert_log (project_id, id desc);
