-- How far each team's mailbox has been read. A new mailbox starts at "now": old mail is never taken in.
create table if not exists mailbox_folders (
  organization_id text not null references organization(id) on delete cascade,
  address text not null,
  folder text not null,
  uid_validity bigint not null,
  last_uid bigint not null,
  -- Messages whose handling failed and that come again, as "4,9".
  retry text not null default '',
  read_at timestamptz not null default now(),
  primary key (organization_id, address, folder)
);
