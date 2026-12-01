-- Support objects for the Edge Function API. The platform baseline (migration 20261201000100) is never edited.

-- Rate limiting: one counter per caller and fixed window. UNLOGGED is fast; a crash only resets the counters.
CREATE UNLOGGED TABLE rate_limits (
    bucket       text        PRIMARY KEY,
    window_start timestamptz NOT NULL,
    hits         integer     NOT NULL
);

CREATE FUNCTION rate_limit_hit(p_bucket text, p_limit integer, p_window_seconds integer)
RETURNS TABLE (allowed boolean, remaining integer, reset_seconds integer)
LANGUAGE plpgsql AS $$
DECLARE
    r rate_limits;
BEGIN
    INSERT INTO rate_limits AS rl (bucket, window_start, hits)
    VALUES (p_bucket, now(), 1)
    ON CONFLICT (bucket) DO UPDATE
    SET window_start = CASE WHEN rl.window_start + make_interval(secs => p_window_seconds) <= now() THEN now() ELSE rl.window_start END,
        hits         = CASE WHEN rl.window_start + make_interval(secs => p_window_seconds) <= now() THEN 1 ELSE rl.hits + 1 END
    RETURNING rl.* INTO r;
    RETURN QUERY SELECT
        r.hits <= p_limit,
        greatest(p_limit - r.hits, 0),
        greatest(ceil(extract(epoch FROM (r.window_start + make_interval(secs => p_window_seconds) - now())))::integer, 0);
END
$$;

CREATE FUNCTION purge_rate_limits() RETURNS integer LANGUAGE plpgsql AS $$
DECLARE
    removed integer;
BEGIN
    DELETE FROM rate_limits WHERE window_start < now() - interval '1 hour';
    GET DIAGNOSTICS removed = ROW_COUNT;
    RETURN removed;
END
$$;

-- The user row is created on the first authenticated request; the id is the token's `sub`.
CREATE FUNCTION ensure_user(p_id uuid, p_username text, p_email text, p_display_name text)
RETURNS users LANGUAGE plpgsql AS $$
DECLARE
    u         users;
    base_name text;
BEGIN
    SELECT * INTO u FROM users WHERE id = p_id;
    IF FOUND THEN
        RETURN u;
    END IF;
    base_name := left(regexp_replace(lower(coalesce(nullif(btrim(p_username), ''),
                 nullif(split_part(coalesce(p_email, ''), '@', 1), ''), 'user')), '[^a-z0-9._-]', '-', 'g'), 90);
    IF EXISTS (SELECT 1 FROM users WHERE lower(username) = base_name) THEN
        base_name := base_name || '-' || left(p_id::text, 8);
    END IF;
    INSERT INTO users (id, username, email, display_name)
    VALUES (p_id, base_name, lower(coalesce(nullif(btrim(p_email), ''), p_id::text || '@users.invalid')),
            left(coalesce(nullif(btrim(p_display_name), ''), base_name), 120))
    ON CONFLICT (id) DO NOTHING;
    SELECT * INTO u FROM users WHERE id = p_id;
    RETURN u;
END
$$;

-- Objects created after the baseline need their own grants for the API role.
GRANT SELECT, INSERT, UPDATE, DELETE ON rate_limits TO tasks_app;
GRANT EXECUTE ON FUNCTION rate_limit_hit(text, integer, integer), purge_rate_limits(), ensure_user(uuid, text, text, text) TO tasks_app;
