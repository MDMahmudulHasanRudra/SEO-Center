-- Open business data (Overture Maps), imported once per area and shared by every team.
create table if not exists places (
  id text primary key,
  name text not null,
  category text,
  -- The basic category and every step of the taxonomy.
  words text[] not null default '{}',
  website text,
  email text,
  phone text,
  socials jsonb not null default '[]',
  country text,
  city text,
  address text,
  lon double precision not null,
  lat double precision not null,
  confidence double precision not null,
  dataset text,
  licence text,
  release text not null,
  updated_at timestamptz not null default now()
);
create index if not exists places_box on places (lon, lat);

create table if not exists place_areas (
  id text primary key,
  label text not null,
  west double precision not null,
  south double precision not null,
  east double precision not null,
  north double precision not null,
  -- running, ready, failed
  state text not null,
  message text,
  release text,
  places int not null default 0,
  started_at timestamptz not null default now(),
  imported_at timestamptz
);

-- How the search for a website's customers is going.
create table if not exists finder_runs (
  project_id text primary key references projects(id) on delete cascade,
  -- working, ready, failed
  state text not null,
  message text not null default '',
  found int not null default 0,
  started_at timestamptz not null default now(),
  last_run_at timestamptz
);

-- Businesses already looked at for a website, so a deleted or blocked one is not added again.
create table if not exists finder_seen (
  project_id text not null references projects(id) on delete cascade,
  place_id text not null,
  at timestamptz not null default now(),
  primary key (project_id, place_id)
);
