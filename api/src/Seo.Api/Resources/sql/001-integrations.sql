-- Credentials typed into the Integrations page. Values are encrypted; the hint is what the page may show.
create table if not exists app_settings (key text primary key, value text not null, hint text, updated_at timestamptz not null default now(), updated_by text);
create table if not exists integration_checks (
  id bigint generated always as identity primary key, integration text not null, ok boolean not null, message text not null, created_at timestamptz not null default now());
create index if not exists integration_checks_latest on integration_checks (integration, id desc);
