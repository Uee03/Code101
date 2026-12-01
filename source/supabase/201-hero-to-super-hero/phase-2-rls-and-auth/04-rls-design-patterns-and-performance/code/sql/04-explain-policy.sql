-- Look at the plan Postgres chooses when a member reads tasks. The user id is made up: only the plan shape matters.
set role authenticated;
set request.jwt.claim.sub = '11111111-1111-1111-1111-111111111111';
explain (costs off)
select * from public.tasks where team_id = '00000000-0000-0000-0000-0000000000a1';
