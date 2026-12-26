-- The owner's public forms: one per website. The key is public: it names the form and gives no rights.
create table if not exists inbound_forms (
  project_id text primary key references projects(id) on delete cascade,
  key text not null unique,
  enabled boolean not null default false,
  settings jsonb not null default '{}',
  updated_at timestamptz not null default now()
);
-- What people sent. words is the consent sentence exactly as it was shown. Deleting a lead deletes their entries.
create table if not exists inbound_entries (
  id text primary key,
  project_id text not null references projects(id) on delete cascade,
  lead_id text references leads(id) on delete cascade,
  at timestamptz not null default now(),
  -- contact, check, test
  kind text not null,
  name text not null,
  contact text not null,
  message text,
  website text,
  words text,
  result jsonb,
  mailed_at timestamptz
);
create index if not exists inbound_entries_project on inbound_entries (project_id, at desc);
