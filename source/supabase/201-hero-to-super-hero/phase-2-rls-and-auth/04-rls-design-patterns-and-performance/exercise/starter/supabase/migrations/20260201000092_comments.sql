-- Exercise: comments on tasks, protected by team membership.
create table public.comments (
  id bigint generated always as identity primary key,
  team_id uuid not null references public.teams (id) on delete cascade,
  task_id bigint not null references public.tasks (id) on delete cascade,
  author_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  body text not null check (char_length(body) between 1 and 1000),
  created_at timestamptz not null default now()
);

alter table public.comments enable row level security;

revoke all on table public.comments from anon, authenticated;
grant select, insert, delete on table public.comments to authenticated;

create index comments_team_id_idx on public.comments (team_id);
create index comments_task_id_idx on public.comments (task_id);

-- TODO 1: a select policy "Members read team comments": private.is_team_member(team_id).
-- TODO 2: an insert policy "Members add their own comments": the caller is a member of team_id
--         and author_id = (select auth.uid()).
-- TODO 3: a delete policy "Authors delete their own comments": author_id = (select auth.uid()).
-- All three policies are for the role authenticated.
