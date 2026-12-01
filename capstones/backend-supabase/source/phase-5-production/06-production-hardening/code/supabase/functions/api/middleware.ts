import type { MiddlewareHandler } from 'hono'
import { verifyBearer } from './auth.ts'
import { config } from './config.ts'
import { type Row, run, sql } from './db.ts'
import type { Ctx, Env } from './http.ts'
import { ApiError, problems } from './problem.ts'

const ALLOW_HEADERS = 'Authorization, Content-Type, If-Match, If-None-Match, Idempotency-Key'
const EXPOSE_HEADERS = 'ETag, Location, RateLimit-Limit, RateLimit-Remaining, RateLimit-Reset, Retry-After, Idempotent-Replayed'

// 1. A trace id, security headers and one JSON log line per request. No token, body or query string is ever logged.
export const trace: MiddlewareHandler<Env> = async (c, next) => {
  const traceId = crypto.randomUUID().replaceAll('-', '')
  const started = performance.now()
  c.set('traceId', traceId)
  c.header('X-Trace-Id', traceId)
  c.header('X-Content-Type-Options', 'nosniff')
  c.header('Cache-Control', 'no-store')
  c.header('Referrer-Policy', 'no-referrer')
  c.header('Content-Security-Policy', "default-src 'none'; frame-ancestors 'none'")
  if (config.publicBaseUrl.startsWith('https://')) c.header('Strict-Transport-Security', 'max-age=31536000; includeSubDomains')
  await next()
  console.log(JSON.stringify({
    ts: new Date().toISOString(),
    level: 'info',
    traceId,
    method: c.req.method,
    path: new URL(c.req.url).pathname,
    status: c.res.status,
    ms: Math.round(performance.now() - started),
    userId: c.get('principal')?.id ?? null,
  }))
}

// 2. CORS allow-list: exact origins only, never a wildcard. Browsers send an OPTIONS preflight first.
export const cors: MiddlewareHandler<Env> = async (c, next) => {
  const origin = c.req.header('Origin')
  const allowed = origin !== undefined && config.corsOrigins.includes(origin)
  if (origin !== undefined && allowed) {
    c.header('Access-Control-Allow-Origin', origin)
    c.header('Vary', 'Origin')
    c.header('Access-Control-Expose-Headers', EXPOSE_HEADERS)
  }
  if (c.req.method !== 'OPTIONS') return await next()
  if (!allowed) throw problems.forbidden('This origin is not allowed.')
  c.header('Access-Control-Allow-Methods', 'GET, POST, PUT, PATCH, DELETE')
  c.header('Access-Control-Allow-Headers', ALLOW_HEADERS)
  c.header('Access-Control-Max-Age', '600')
  return c.body(null, 204)
}

// 3. Who is calling? A bad token is remembered here and answered with 401 only by the routes that need a user.
export const authenticate: MiddlewareHandler<Env> = async (c, next) => {
  c.set('principal', null)
  const header = c.req.header('Authorization')
  if (header) {
    try {
      c.set('principal', await verifyBearer(header))
    } catch (error) {
      c.set('authError', error instanceof ApiError ? error.message : 'The access token is invalid.')
    }
  }
  await next()
}

// 4. Fixed-window rate limit kept in Postgres (an Edge Function has no memory that survives between requests).
export const rateLimit: MiddlewareHandler<Env> = async (c, next) => {
  const principal = c.get('principal')
  const forwarded = c.req.header('X-Forwarded-For')?.split(',')[0].trim()
  const bucket = principal ? `user:${principal.id}` : `ip:${forwarded || 'unknown'}`
  const limit = principal ? config.rateLimit : config.rateLimitAnonymous
  let rows: Row[]
  try {
    rows = await run(sql, 'SELECT * FROM rate_limit_hit($1, $2, 60)', [bucket, limit])
  } catch {
    return await next() // the database is down: the handlers answer 503 themselves
  }
  const hit = rows[0]
  c.header('RateLimit-Limit', String(limit))
  c.header('RateLimit-Remaining', String(hit.remaining))
  c.header('RateLimit-Reset', String(hit.reset_seconds))
  if (!hit.allowed) {
    throw new ApiError(429, 'rate-limited', 'Too many requests. Slow down.', { headers: { 'Retry-After': String(Math.max(1, Number(hit.reset_seconds))) } })
  }
  await next()
}

// Used by the routes -------------------------------------------------------------

export function requireUser(c: Ctx) {
  const principal = c.get('principal')
  if (!principal) throw problems.unauthorized(c.get('authError') || undefined)
  return principal
}

// Scope check: a valid token without the scope gets 403. Role and team checks come later, inside the handler.
export const need = (scope: string): MiddlewareHandler<Env> => async (c, next) => {
  if (!requireUser(c).scopes.includes(scope)) throw problems.forbidden(`The scope ${scope} is required.`)
  await next()
}
