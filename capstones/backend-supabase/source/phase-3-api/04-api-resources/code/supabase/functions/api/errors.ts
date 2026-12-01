import type { Hono } from 'hono'
import { toApiError } from './db.ts'
import type { Ctx, Env } from './http.ts'
import { ApiError, problemBody, problems } from './problem.ts'

// Every error leaves the API as RFC 9457 problem details, with the headers that were already prepared (CORS, RateLimit-*).
export function errorResponse(c: Ctx, error: unknown): Response {
  const problem = toApiError(error)
  const traceId = c.get('traceId') ?? ''
  if (problem.status >= 500) {
    const cause = error instanceof Error ? `${error.name}: ${error.message}` : String(error)
    console.error(JSON.stringify({ level: 'error', traceId, status: problem.status, cause }))
  }
  const headers = new Headers(c.res.headers)
  headers.set('Content-Type', 'application/problem+json')
  for (const [name, value] of Object.entries(problem.extra.headers ?? {})) headers.set(name, value)
  const instance = new URL(c.req.url).pathname.replace(/^\/api/, '') || '/'
  return new Response(JSON.stringify(problemBody(problem, instance, traceId)), { status: problem.status, headers })
}

// Hono answers an unknown path and a known path with the wrong method the same way; the contract wants 404 and 405.
export function notFoundResponse(c: Ctx, app: Hono<Env>): Response {
  const path = new URL(c.req.url).pathname
  const allow = new Set<string>()
  for (const route of app.routes) {
    if (route.method === 'ALL' || route.method === c.req.method) continue
    const pattern = new RegExp(`^${route.path.replace(/:[^/]+/g, '[^/]+')}$`)
    if (pattern.test(path)) allow.add(route.method)
  }
  const problem: ApiError = allow.size ? problems.methodNotAllowed([...allow].sort()) : problems.notFound('The path')
  return errorResponse(c, problem)
}
