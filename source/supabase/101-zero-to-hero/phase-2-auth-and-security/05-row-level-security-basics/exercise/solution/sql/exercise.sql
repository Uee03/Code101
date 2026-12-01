-- Exercise solution: private bookmarks.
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

create policy "Users read their own bookmarks"
  on public.bookmarks
  for select
  to authenticated
  using ((select auth.uid()) = user_id);

create policy "Users add their own bookmarks"
  on public.bookmarks
  for insert
  to authenticated
  with check ((select auth.uid()) = user_id);

create policy "Users delete their own bookmarks"
  on public.bookmarks
  for delete
  to authenticated
  using ((select auth.uid()) = user_id);

create index bookmarks_user_id_idx on public.bookmarks (user_id);

select policyname, cmd
from pg_policies
where schemaname = 'public' and tablename = 'bookmarks'
order by policyname;
