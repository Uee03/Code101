-- Chapter 02: global roles and the custom access token hook.
-- Supabase Auth has no roles or scopes of its own for this contract, so the hook adds two claims to every access token:
--   roles  ["admin"] or ["member"]            (from app_roles, default member)
--   scope  "tasks:read tasks:write [tasks:admin]"   (derived from the role)

CREATE TABLE app_roles (
    user_id    uuid        PRIMARY KEY,
    role       text        NOT NULL CHECK (role IN ('admin', 'member')),
    updated_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE app_roles ENABLE ROW LEVEL SECURITY;
CREATE POLICY auth_hook_read ON app_roles FOR SELECT TO supabase_auth_admin USING (true);
REVOKE ALL ON app_roles FROM PUBLIC, anon, authenticated;
GRANT SELECT ON app_roles TO supabase_auth_admin;

CREATE FUNCTION public.custom_access_token_hook(event jsonb) RETURNS jsonb
LANGUAGE plpgsql STABLE AS $$
DECLARE
    claims    jsonb := event -> 'claims';
    user_role text;
    scopes    text;
BEGIN
    SELECT role INTO user_role FROM public.app_roles WHERE user_id = (event ->> 'user_id')::uuid;
    user_role := coalesce(user_role, 'member');
    scopes := CASE user_role WHEN 'admin' THEN 'tasks:read tasks:write tasks:admin' ELSE 'tasks:read tasks:write' END;
    claims := jsonb_set(claims, '{roles}', to_jsonb(ARRAY[user_role]));
    claims := jsonb_set(claims, '{scope}', to_jsonb(scopes));
    RETURN jsonb_set(event, '{claims}', claims);
END
$$;

GRANT USAGE ON SCHEMA public TO supabase_auth_admin;
GRANT EXECUTE ON FUNCTION public.custom_access_token_hook(jsonb) TO supabase_auth_admin;
REVOKE EXECUTE ON FUNCTION public.custom_access_token_hook(jsonb) FROM PUBLIC, anon, authenticated;
