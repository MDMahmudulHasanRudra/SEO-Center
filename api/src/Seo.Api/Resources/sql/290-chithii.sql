-- Interested leads on their way to Chithii: one row each, so a lead is posted once and waits while Chithii is down.
create table if not exists chithii_handovers (
  lead_id text primary key references leads(id) on delete cascade,
  project_id text not null references projects(id) on delete cascade,
  summary text not null,
  tries int not null default 0,
  next_at timestamptz not null default now(),
  -- Sent, or given up: nothing more is posted for this lead.
  done_at timestamptz
);
create index if not exists chithii_handovers_due on chithii_handovers (next_at) where done_at is null;
-- Webhook events already acted on: each counts once.
create table if not exists chithii_events (
  organization_id text not null,
  event_id text not null,
  at timestamptz not null default now(),
  primary key (organization_id, event_id)
);
