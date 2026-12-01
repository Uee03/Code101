-- Exercise: add an ingredients table that is as safe as recipes.
drop table if exists public.ingredients;

-- TODO 1: create public.ingredients with these columns:
--   id (bigint identity primary key)
--   recipe_id (bigint, not null, references public.recipes (id), on delete cascade)
--   name (text, not null)
--   grams (integer, not null, must be greater than 0)

-- TODO 2: switch on row level security for public.ingredients.

-- TODO 3: revoke all privileges from anon and authenticated, grant select to both,
--         then create a select policy named "Ingredients are public to read" using (true).

insert into public.ingredients (recipe_id, name, grams) values
  (1, 'Red lentils', 200),
  (1, 'Onion', 150),
  (2, 'Egg', 120);

select r.title, i.name, i.grams
from public.ingredients i
join public.recipes r on r.id = i.recipe_id
order by i.id;
