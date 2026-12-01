-- Lesson 02: a small public table. Safe to run again: it starts by dropping the old copy.
drop table if exists public.recipes cascade;

create table public.recipes (
  id bigint generated always as identity primary key,
  title text not null,
  minutes integer not null check (minutes > 0),
  vegetarian boolean not null default false,
  created_at timestamptz not null default now()
);

-- Row Level Security: switched on from the first minute (explained in lesson 05).
alter table public.recipes enable row level security;

-- Grants: which database roles may even try. Visitors (anon) and signed-in users may only read.
revoke all on table public.recipes from anon, authenticated;
grant select on table public.recipes to anon, authenticated;

-- Policy: which rows those roles may read. These recipes are public.
create policy "Recipes are public to read"
  on public.recipes
  for select
  to anon, authenticated
  using (true);

insert into public.recipes (title, minutes, vegetarian) values
  ('Lentil soup', 40, true),
  ('Cheese omelette', 10, true),
  ('Chicken curry', 55, false),
  ('Tomato pasta', 20, true);

select id, title, minutes, vegetarian from public.recipes order by id;
