begin;
select plan(3);

select ok(
  not has_function_privilege('anon', 'public.custom_access_token_hook(jsonb)', 'execute'),
  'anon cannot call the access token hook'
);

-- TODO 1: assert that authenticated cannot execute public.custom_access_token_hook(jsonb) (use ok(not has_function_privilege(...))).

-- TODO 2: assert that supabase_auth_admin CAN execute it (use ok(has_function_privilege(...))).

select * from finish();
rollback;
