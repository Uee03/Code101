-- Exercise solution: an ingredients table that is as safe as recipes.
drop table if exists public.ingredients;

create table public.ingredients (
  id bigint generated always as identity primary key,
  recipe_id bigint not null references public.recipes (id) on delete cascade,
  name text not null,
  grams integer not null check (grams > 0)
);

alter table public.ingredients enable row level security;

revoke all on table public.ingredients from anon, authenticated;
grant select on table public.ingredients to anon, authenticated;

create policy "Ingredients are public to read"
  on public.ingredients
  for select
  to anon, authenticated
  using (true);

insert into public.ingredients (recipe_id, name, grams) values
  (1, 'Red lentils', 200),
  (1, 'Onion', 150),
  (2, 'Egg', 120);

select r.title, i.name, i.grams
from public.ingredients i
join public.recipes r on r.id = i.recipe_id
order by i.id;
