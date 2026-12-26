-- Who approved a message, when it was claimed for sending, how often it was tried, and when it came back.
alter table lead_messages add column if not exists approved_by text;
alter table lead_messages add column if not exists claimed_at timestamptz;
alter table lead_messages add column if not exists attempts int not null default 0;
alter table lead_messages add column if not exists bounced_at timestamptz;
-- One row per message that left (or may have left). The key is what makes "never twice" true: it survives
-- a restart, a second project of the same team, and a lead that was deleted and found again.
-- step: 1 first message, 2 and 3 follow-ups, 0 the answer to a form. All limits are counted from here.
create table if not exists outreach_written (
  organization_id text not null,
  email_hash text not null,
  step int not null,
  project_id text not null,
  lead_id text not null,
  domain text not null default '',
  bounced boolean not null default false,
  at timestamptz not null,
  primary key (organization_id, email_hash, step)
);
create index if not exists outreach_written_at on outreach_written (organization_id, at desc);
