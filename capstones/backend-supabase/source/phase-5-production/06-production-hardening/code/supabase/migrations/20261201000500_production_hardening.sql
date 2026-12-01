-- Chapter 06: what the Supabase advisors and a production review ask for.

-- 1. Extensions do not belong in public: the Data API would expose their functions. The GIN index on tasks.title keeps working.
ALTER EXTENSION pg_trgm SET SCHEMA extensions;

-- 2. Housekeeping with pg_cron, only where the extension is available: expired idempotency keys and old rate-limit counters.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_available_extensions WHERE name = 'pg_cron') THEN
        CREATE EXTENSION IF NOT EXISTS pg_cron WITH SCHEMA pg_catalog;
        PERFORM cron.schedule('purge-idempotency-keys', '17 * * * *', 'SELECT public.purge_expired_idempotency_keys()');
        PERFORM cron.schedule('purge-rate-limits', '*/15 * * * *', 'SELECT public.purge_rate_limits()');
    END IF;
END
$$;
