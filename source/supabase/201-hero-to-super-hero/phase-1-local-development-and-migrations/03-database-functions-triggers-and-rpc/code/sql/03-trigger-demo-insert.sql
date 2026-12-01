-- Create one demo task in the seeded team (runs as the database owner, so RLS is bypassed).
delete from public.tasks where title like 'Trigger demo%';

insert into public.tasks (team_id, title)
values ('00000000-0000-0000-0000-0000000000a1', 'Trigger demo')
returning title, created_at = updated_at as untouched;
