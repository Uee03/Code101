// Every setting comes from the environment: supabase/functions/.env locally, `supabase secrets set` when hosted.
function required(name: string): string {
  const value = Deno.env.get(name)
  if (!value) throw new Error(`missing environment variable ${name}`)
  return value
}

function positive(name: string, fallback: number): number {
  const value = Number(Deno.env.get(name) ?? fallback)
  if (!Number.isInteger(value) || value < 1) throw new Error(`${name} must be a positive integer`)
  return value
}

const mode = Deno.env.get('AUTH_MODE') ?? 'supabase'
if (mode !== 'supabase' && mode !== 'oidc') throw new Error('AUTH_MODE must be supabase or oidc')

function databaseUrl(): string {
  const explicit = Deno.env.get('TASKS_APP_DATABASE_URL')
  if (explicit) return explicit
  // Local stack: reuse the host and database of SUPABASE_DB_URL, but connect as the limited role tasks_app.
  const url = new URL(required('SUPABASE_DB_URL'))
  // Under `supabase start` the host is supabase_db_<project>, which postgres.js cannot resolve; the container's network alias is `db`.
  if (url.hostname.startsWith('supabase_db_')) url.hostname = 'db'
  url.username = 'tasks_app'
  url.password = required('TASKS_APP_PASSWORD')
  return url.toString()
}

const explicitJwks = Deno.env.get('JWKS_URL')

export const config = {
  authMode: mode,
  issuer: required('TOKEN_ISSUER'),
  audience: required('TOKEN_AUDIENCE'),
  algorithms: mode === 'oidc' ? ['RS256'] : ['ES256', 'RS256'],
  // Supabase mode without JWKS_URL uses the key set Supabase injects; otherwise keys are fetched and cached from JWKS_URL.
  localJwks: mode === 'supabase' && !explicitJwks ? (Deno.env.get('SUPABASE_JWKS') ?? '') : '',
  jwksUrl: explicitJwks ?? (mode === 'oidc' ? required('JWKS_URL') : `${required('SUPABASE_URL')}/auth/v1/.well-known/jwks.json`),
  databaseUrl: databaseUrl(),
  publicBaseUrl: (Deno.env.get('PUBLIC_BASE_URL') ?? 'http://localhost:8000').replace(/\/+$/, ''),
  corsOrigins: (Deno.env.get('CORS_ORIGINS') ?? 'http://localhost:4200,http://localhost:5173')
    .split(',')
    .map((origin) => origin.trim())
    .filter(Boolean),
  rateLimit: positive('RATE_LIMIT_PER_MINUTE', 100),
  rateLimitAnonymous: positive('RATE_LIMIT_ANONYMOUS_PER_MINUTE', 30),
  maxBodyBytes: 1_048_576,
  version: '1.0.0',
}
