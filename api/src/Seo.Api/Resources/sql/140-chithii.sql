-- One Chithii project opens one team. See docs/chithii.md.
create table if not exists chithii_connections (
  id text primary key, customer_id text not null, project_id text not null unique, organization_id text not null unique references organization(id) on delete cascade,
  paused boolean not null default false, created_at timestamptz not null default now());
create index if not exists chithii_connections_customer on chithii_connections (customer_id);
