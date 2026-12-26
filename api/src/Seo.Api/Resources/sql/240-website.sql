-- Who is applying a change right now, what an apply left behind (pull request, created post) and the one-time WordPress return ticket.
alter table site_changes add column if not exists claimed_at timestamptz;
create table if not exists site_connect_states (
  state_hash text primary key,
  project_id text not null references projects(id) on delete cascade,
  user_id text not null,
  url text not null,
  expires_at timestamptz not null
);
