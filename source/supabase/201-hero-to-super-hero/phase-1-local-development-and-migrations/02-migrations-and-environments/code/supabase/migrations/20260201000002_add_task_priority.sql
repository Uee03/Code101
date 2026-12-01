-- Lesson 02: a forward-only change. Existing rows get the default priority 2.
alter table public.tasks
  add column priority smallint not null default 2 check (priority between 1 and 3);
