-- The team that runs this server. Fixed when the first team is made, so no other team can ever move up into its place.
create table if not exists server_team (one boolean primary key default true check (one), organization_id text not null);
insert into server_team (organization_id) select id from organization order by created_at, id limit 1 on conflict (one) do nothing;
-- The keys every other team connected for itself, encrypted like app_settings, which holds the server team's own.
create table if not exists organization_settings (
  organization_id text not null references organization(id) on delete cascade, key text not null, value text not null, hint text,
  updated_at timestamptz not null default now(), updated_by text, primary key (organization_id, key));
-- Empty for the server team.
alter table integration_checks add column if not exists organization_id text references organization(id) on delete cascade;
create index if not exists integration_checks_team on integration_checks (organization_id, integration, id desc);
