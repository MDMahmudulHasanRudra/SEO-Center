-- An idea and the article written from it. Nothing here is on the website until it has gone through ISiteWriter.
create table if not exists articles (
  id text primary key,
  project_id text not null references projects(id) on delete cascade,
  topic text not null,
  -- The words that make two ideas the same one, such as a city or a plural.
  key text not null,
  why text not null default '',
  -- search (Search Console), suggest (what people type), owner
  source text not null,
  sort int not null,
  state text not null default 'idea' check (state in ('idea', 'writing', 'ready', 'publishing', 'sent', 'rejected')),
  title text,
  description text,
  -- Plain text with ## headings and - lists, so the owner can edit it.
  body text,
  -- Each failed quality check, in words.
  checks jsonb not null default '[]',
  blocked boolean not null default false,
  change_id text,
  url text,
  message text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  written_at timestamptz,
  sent_at timestamptz
);
create unique index if not exists articles_topic on articles (project_id, key);
create index if not exists articles_state on articles (project_id, state, sort);
