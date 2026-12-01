-- Exercise: private bookmarks.
drop table if exists public.bookmarks cascade;

create table public.bookmarks (
  id bigint generated always as identity primary key,
  user_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  url text not null,
  created_at timestamptz not null default now()
);

alter table public.bookmarks enable row level security;

revoke all on table public.bookmarks from anon, authenticated;
grant select, insert, delete on table public.bookmarks to authenticated;

-- The owner check is: (select auth.uid()) = user_id
-- TODO 1: a select policy named "Users read their own bookmarks" for authenticated, using the owner check.
-- TODO 2: an insert policy named "Users add their own bookmarks" for authenticated, with check (the owner check).
-- TODO 3: a delete policy named "Users delete their own bookmarks" for authenticated, using the owner check.

create index bookmarks_user_id_idx on public.bookmarks (user_id);

select policyname, cmd
from pg_policies
where schemaname = 'public' and tablename = 'bookmarks'
order by policyname;
