-- The address each person last opened the app at, for links in scheduled mail when PublicUrl is not set.
create table if not exists app_addresses (user_id text primary key, url text not null, updated_at timestamptz not null default now());
