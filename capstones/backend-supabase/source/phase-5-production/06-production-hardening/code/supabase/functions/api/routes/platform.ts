import { Hono } from 'hono'
import { config } from '../config.ts'
import { run, sql, ts, withTx } from '../db.ts'
import { after, decodeCursor, type Env, likePrefix, parseLimit, runPage } from '../http.ts'
import { need, requireUser } from '../middleware.ts'

export const platform = new Hono<Env>()

// Public: no token. 200 when the database answers, 503 and "degraded" when it does not.
platform.get('/health', async (c) => {
  try {
    await run(sql, 'SELECT 1')
    return c.json({ status: 'ok', version: config.version, database: 'up' })
  } catch {
    return c.json({ status: 'degraded', version: config.version, database: 'down' }, 503)
  }
})

// The caller, with roles and scopes from the token and teams from the database.
platform.get('/v1/me', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const me = await withTx(principal, async (tx) => {
    const [user] = await run(tx, 'SELECT id, username, email, display_name AS "displayName" FROM users WHERE id = $1', [principal.id])
    const teams = await run(
      tx,
      'SELECT m.team_id AS "teamId", t.name, m.role FROM team_members m JOIN teams t ON t.id = m.team_id WHERE m.user_id = $1 ORDER BY t.name',
      [principal.id],
    )
    return { ...user, roles: principal.roles, scopes: principal.scopes, teams }
  })
  return c.json(me)
})

platform.get('/v1/users', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = []
  const where: string[] = []
  const q = c.req.query('q')
  if (q) {
    const like = params.push(likePrefix(q))
    where.push(`(lower(u.username) LIKE lower($${like}) OR lower(u.display_name) LIKE lower($${like}))`)
  }
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'users'), 'u.created_at', 'u.id', 'asc', ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, (tx) =>
    runPage(tx, {
      columns: 'u.id, u.username, u.display_name AS "displayName"',
      from: 'users u',
      where,
      params,
      order: 'u.created_at, u.id',
      keys: [ts('u.created_at'), 'u.id::text'],
      sort: 'users',
      limit,
    }))
  return c.json(page)
})
