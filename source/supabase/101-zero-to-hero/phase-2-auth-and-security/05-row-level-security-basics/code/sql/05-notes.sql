-- Lesson 05: private notes. Safe to run again.
drop table if exists public.notes cascade;

create table public.notes (
  id bigint generated always as identity primary key,
  user_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  body text not null check (char_length(body) between 1 and 500),
  created_at timestamptz not null default now()
);

alter table public.notes enable row level security;

-- Grants: only signed-in users may touch notes. Visitors (anon) get nothing.
revoke all on table public.notes from anon, authenticated;
grant select, insert, update, delete on table public.notes to authenticated;

-- Policies: a signed-in user sees and changes only the rows where user_id is their own id.
create policy "Users read their own notes"
  on public.notes
  for select
  to authenticated
  using ((select auth.uid()) = user_id);

create policy "Users add their own notes"
  on public.notes
  for insert
  to authenticated
  with check ((select auth.uid()) = user_id);

create policy "Users change their own notes"
  on public.notes
  for update
  to authenticated
  using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);

create policy "Users delete their own notes"
  on public.notes
  for delete
  to authenticated
  using ((select auth.uid()) = user_id);

-- An index on the column the policies compare keeps lookups fast as the table grows.
create index notes_user_id_idx on public.notes (user_id);
