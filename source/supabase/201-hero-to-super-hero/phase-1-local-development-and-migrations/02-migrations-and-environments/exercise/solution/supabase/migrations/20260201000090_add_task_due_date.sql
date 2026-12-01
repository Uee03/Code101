-- Exercise solution: add a due date to tasks, as a new forward-only migration.
alter table public.tasks add column due_date date;
