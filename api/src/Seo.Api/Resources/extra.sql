-- Tables this edition adds to the original schema. Runs at every start.
create table if not exists app_cache (key text primary key, value text not null, expires_at timestamptz not null);
create index if not exists app_cache_expires on app_cache (expires_at);
create table if not exists provider_costs (
  id bigint generated always as identity primary key, organization_id text, project_id text, provider text not null,
  operation text not null, usd double precision not null, created_at timestamptz not null default now());
create index if not exists provider_costs_created on provider_costs (created_at);
create table if not exists stored_files (key text primary key, content bytea not null, content_type text not null, created_at timestamptz not null default now());
-- What a running site audit still has to visit, and who links where. Emptied when the audit ends.
create table if not exists audit_frontier (
  id bigint generated always as identity primary key, audit_id text not null references audits(id) on delete cascade, url text not null, depth integer,
  source text not null, in_sitemap boolean not null default false, done boolean not null default false, unique (audit_id, url));
create index if not exists audit_frontier_pending on audit_frontier (audit_id, id) where not done;
create table if not exists audit_links (audit_id text not null references audits(id) on delete cascade, page_id text not null, url text not null, targets text[] not null, primary key (audit_id, page_id));
create table if not exists oauth_clients (id text primary key, name text, redirect_uris text[] not null, auth_method text not null, secret_hash text, created_at timestamptz not null, expires_at timestamptz not null);
create table if not exists oauth_grants (id text primary key, client_id text not null references oauth_clients(id) on delete cascade, user_id text not null references "user"(id) on delete cascade,
  organization_id text not null references organization(id) on delete cascade, redirect_host text not null, created_at timestamptz not null);
create index if not exists oauth_grants_user on oauth_grants (user_id);
create table if not exists oauth_codes (hash text primary key, grant_id text not null references oauth_grants(id) on delete cascade, redirect_uri text not null, challenge text not null, expires_at timestamptz not null);
create table if not exists oauth_tokens (hash text primary key, grant_id text not null references oauth_grants(id) on delete cascade, refresh boolean not null, expires_at timestamptz not null, replaced_at timestamptz);
create index if not exists oauth_tokens_grant on oauth_tokens (grant_id);
