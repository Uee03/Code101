-- Reference data for local development. It runs after the migrations on every `db reset`.
insert into public.teams (id, name)
values ('00000000-0000-0000-0000-0000000000a1', 'Demo team')
on conflict (id) do nothing;
