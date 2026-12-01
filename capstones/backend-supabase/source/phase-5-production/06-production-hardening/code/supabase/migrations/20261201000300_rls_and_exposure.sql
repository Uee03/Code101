-- Chapter 02: nothing is exposed by default, every table has row level security, and the Data API gets read-only access to what a user may see.
-- The Edge Function API connects as tasks_app and does its own checks; these policies protect the other door (PostgREST) and any later Realtime use.

-- 1. Take away what Supabase's default privileges may have granted, and what PUBLIC has on our functions.
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM anon, authenticated;
ALTER DEFAULT PRIVILEGES FOR ROLE postgres IN SCHEMA public REVOKE ALL ON TABLES FROM anon, authenticated;
ALTER DEFAULT PRIVILEGES FOR ROLE postgres IN SCHEMA public REVOKE ALL ON FUNCTIONS FROM anon, authenticated;
REVOKE ALL ON FUNCTION
    create_team(text, text, uuid, uuid),
    complete_task(uuid, uuid, integer),
    reassign_task(uuid, uuid, uuid, integer),
    purge_expired_idempotency_keys(),
    rate_limit_hit(text, integer, integer),
    purge_rate_limits(),
    ensure_user(uuid, text, text, text)
FROM PUBLIC, anon, authenticated;

-- 2. Helper functions in a schema the Data API does not expose. SECURITY DEFINER lets them read team_members without recursion.
CREATE SCHEMA IF NOT EXISTS private;
GRANT USAGE ON SCHEMA private TO authenticated;

CREATE FUNCTION private.is_admin() RETURNS boolean
LANGUAGE sql STABLE SET search_path = '' AS $$
    SELECT coalesce((SELECT auth.jwt() -> 'roles') ? 'admin', false)
$$;

CREATE FUNCTION private.can_see_team(p_team uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT private.is_admin() OR EXISTS (
        SELECT 1 FROM public.team_members m WHERE m.team_id = p_team AND m.user_id = (SELECT auth.uid())
    )
$$;

CREATE FUNCTION private.can_see_project(p_project uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT EXISTS (SELECT 1 FROM public.projects p WHERE p.id = p_project AND private.can_see_team(p.team_id))
$$;

CREATE FUNCTION private.can_see_task(p_task uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT EXISTS (
        SELECT 1 FROM public.tasks t JOIN public.projects p ON p.id = t.project_id
        WHERE t.id = p_task AND private.can_see_team(p.team_id)
    )
$$;

REVOKE ALL ON FUNCTION private.is_admin(), private.can_see_team(uuid), private.can_see_project(uuid), private.can_see_task(uuid) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION private.is_admin(), private.can_see_team(uuid), private.can_see_project(uuid), private.can_see_task(uuid) TO authenticated;

-- 3. Row level security on every table.
ALTER TABLE users            ENABLE ROW LEVEL SECURITY;
ALTER TABLE teams            ENABLE ROW LEVEL SECURITY;
ALTER TABLE team_members     ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects         ENABLE ROW LEVEL SECURITY;
ALTER TABLE tasks            ENABLE ROW LEVEL SECURITY;
ALTER TABLE comments         ENABLE ROW LEVEL SECURITY;
ALTER TABLE audit_log        ENABLE ROW LEVEL SECURITY;
ALTER TABLE idempotency_keys ENABLE ROW LEVEL SECURITY;
ALTER TABLE rate_limits      ENABLE ROW LEVEL SECURITY;

-- 4. Signed-in users may read, never write, what they belong to. Users expose three columns only (no e-mail).
GRANT SELECT (id, username, display_name) ON users TO authenticated;
GRANT SELECT ON teams, team_members, projects, tasks, comments TO authenticated;

CREATE POLICY users_read   ON users        FOR SELECT TO authenticated USING (true);
CREATE POLICY teams_read   ON teams        FOR SELECT TO authenticated USING (private.can_see_team(id));
CREATE POLICY members_read ON team_members FOR SELECT TO authenticated USING (private.can_see_team(team_id));
CREATE POLICY projects_read ON projects    FOR SELECT TO authenticated USING (private.can_see_team(team_id));
CREATE POLICY tasks_read   ON tasks        FOR SELECT TO authenticated USING (private.can_see_project(project_id));
CREATE POLICY comments_read ON comments    FOR SELECT TO authenticated USING (private.can_see_task(task_id));

-- 5. The API role is the trusted tier: it passes every policy, the API code decides who may do what.
--    The audit log stays append-only (tasks_app has no UPDATE or DELETE right on it).
CREATE POLICY api_all ON users            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON teams            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON team_members     FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON projects         FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON tasks            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON comments         FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON idempotency_keys FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON rate_limits      FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_read   ON audit_log FOR SELECT TO tasks_app USING (true);
CREATE POLICY api_append ON audit_log FOR INSERT TO tasks_app WITH CHECK (true);
