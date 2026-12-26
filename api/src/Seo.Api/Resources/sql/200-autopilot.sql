-- One row per website the autopilot works for. The switches are the owner's; code only ever pauses.
create table if not exists autopilot (
  project_id text primary key references projects(id) on delete cascade,
  profile jsonb not null default '{}',
  customers_on boolean not null default false,
  seo_on boolean not null default false,
  -- Ask before the first message to somebody / before a change on the website.
  ask_customers boolean not null default true,
  ask_seo boolean not null default true,
  -- New articles have their own switch: publishing unread texts is the owner's decision per website.
  ask_articles boolean not null default true,
  -- When the owner read the sample messages and said yes. Nobody is written to before that.
  approved_at timestamptz,
  approved_by text,
  paused_at timestamptz,
  paused_by text,
  pause_reason text,
  updated_at timestamptz not null default now()
);
-- Everything the autopilot did, in plain sentences. needs = waits for the owner.
create table if not exists autopilot_log (
  id bigint generated always as identity primary key,
  project_id text not null references projects(id) on delete cascade,
  at timestamptz not null default now(),
  half text not null check (half in ('customers', 'seo', 'system')),
  kind text not null,
  text text not null,
  link text,
  ref text,
  needs boolean not null default false,
  answered_at timestamptz
);
create index if not exists autopilot_log_project on autopilot_log (project_id, id desc);
create unique index if not exists autopilot_log_needs on autopilot_log (project_id, kind, coalesce(ref, '')) where needs and answered_at is null;

create table if not exists leads (
  id text primary key,
  project_id text not null references projects(id) on delete cascade,
  name text not null,
  -- The registrable domain, E.164 phone and lower-case email: what makes two finds the same lead.
  domain text,
  phone text,
  email text,
  -- role (info@), business (a free mailbox that carries the business name), person, unknown
  email_kind text,
  website text,
  country text,
  city text,
  address text,
  category text,
  language text,
  -- places, website-form, website-check, import, manual, chat
  source text not null,
  source_url text,
  licence text,
  external_id text,
  -- [{kind, value, sourceUrl, at, type}] and [{id, text, url, at}]: every fact keeps where it was seen.
  contacts jsonb not null default '[]',
  signals jsonb not null default '[]',
  score int,
  reasons jsonb not null default '[]',
  stage text not null default 'new' check (stage in ('new', 'contacted', 'replied', 'interested', 'won', 'lost')),
  stage_at timestamptz not null default now(),
  lost_reason text,
  value numeric,
  currency text,
  -- {at, words, channel}: somebody who asked to be contacted.
  consent jsonb,
  -- Read again and scored at this time; null until then.
  checked_at timestamptz,
  -- When their website last gave no answer; null once it answered again. What was seen before is kept.
  unreadable_at timestamptz,
  chithii_id text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);
create unique index if not exists leads_domain on leads (project_id, domain) where domain is not null;
create unique index if not exists leads_external on leads (project_id, external_id) where external_id is not null;
create index if not exists leads_phone on leads (project_id, phone) where phone is not null;
create index if not exists leads_email on leads (project_id, email) where email is not null;
create index if not exists leads_stage on leads (project_id, stage, score desc nulls last);

create table if not exists lead_events (
  id bigint generated always as identity primary key,
  lead_id text not null references leads(id) on delete cascade,
  at timestamptz not null default now(),
  -- found, stage, note, message, reply, handover, form
  kind text not null,
  text text not null,
  by_user text
);
create index if not exists lead_events_lead on lead_events (lead_id, id desc);

create table if not exists lead_messages (
  id text primary key,
  project_id text not null references projects(id) on delete cascade,
  lead_id text not null references leads(id) on delete cascade,
  direction text not null check (direction in ('out', 'in')),
  channel text not null default 'email',
  -- 1 is the first message, 2 and 3 are follow-ups; null is an answer in a conversation.
  step int,
  -- out: waiting (for the owner), queued, sending, sent, failed, unknown, cancelled. in: received
  status text not null,
  subject text,
  body text not null,
  -- The checked facts the text uses, and the outreach rule that allowed it.
  facts jsonb,
  rule text,
  -- in: interested, question, not-now, unsubscribe, out-of-office, wrong-person, person-needed
  label text,
  message_id text,
  in_reply_to text,
  send_after timestamptz,
  sent_at timestamptz,
  error text,
  created_at timestamptz not null default now()
);
create unique index if not exists lead_messages_step on lead_messages (lead_id, step) where step is not null;
create unique index if not exists lead_messages_message on lead_messages (project_id, message_id) where message_id is not null;
create index if not exists lead_messages_due on lead_messages (status, send_after);
create index if not exists lead_messages_lead on lead_messages (lead_id, created_at);

-- People and companies who must never be written to again. Kept when a lead is deleted, so only a hash is stored.
create table if not exists lead_suppressions (
  organization_id text not null,
  kind text not null check (kind in ('email', 'domain', 'phone')),
  hash text not null,
  hint text not null,
  reason text not null,
  created_at timestamptz not null default now(),
  primary key (organization_id, kind, hash)
);

-- How to reach a website to change it. One per project; the password or token is sealed.
create table if not exists site_connections (
  project_id text primary key references projects(id) on delete cascade,
  kind text not null check (kind in ('wordpress', 'github', 'paste')),
  url text not null,
  username text,
  secret text,
  info jsonb not null default '{}',
  ok boolean not null default true,
  message text,
  checked_at timestamptz,
  created_at timestamptz not null default now()
);
-- Every change to the website, before it is made and after. Nothing is changed without a row here.
create table if not exists site_changes (
  id text primary key,
  project_id text not null references projects(id) on delete cascade,
  recipe text not null,
  url text,
  title text not null,
  reason text not null,
  -- PageEdit or NewPost, and the PageSnapshot before and after.
  edit jsonb not null,
  before jsonb,
  after jsonb,
  -- waiting (for the owner), approved, applying, applied, byhand (for the owner to paste), failed, rejected, undone
  status text not null,
  message text,
  article_id text,
  baseline jsonb,
  -- early, helped, none, hurt
  verdict text,
  result jsonb,
  judged_at timestamptz,
  applied_at timestamptz,
  undone_at timestamptz,
  created_at timestamptz not null default now()
);
create index if not exists site_changes_project on site_changes (project_id, created_at desc);
create index if not exists site_changes_url on site_changes (project_id, url);
