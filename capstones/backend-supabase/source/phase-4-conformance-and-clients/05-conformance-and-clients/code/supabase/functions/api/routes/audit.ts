import { Hono } from 'hono'
import { requireAdmin } from '../access.ts'
import { ts, withTx } from '../db.ts'
import { after, dateTime, decodeCursor, type Env, oneOf, parseLimit, queryParam, runPage, uuid } from '../http.ts'
import { need, requireUser } from '../middleware.ts'

export const audit = new Hono<Env>()

// Admin only (scope tasks:admin). Newest first; the id of an entry is a bigint, so it travels as a string until the end.
audit.get('/v1/audit-log', need('tasks:admin'), async (c) => {
  const principal = requireUser(c)
  requireAdmin(principal)
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = []
  const where: string[] = []
  const filters: [string | undefined, string][] = [
    [queryParam(c, 'entityType', oneOf('team', 'member', 'project', 'task', 'comment')), 'a.entity_type = $'],
    [queryParam(c, 'entityId', uuid), 'a.entity_id = $'],
    [queryParam(c, 'actorId', uuid), 'a.actor_id = $'],
    [queryParam(c, 'from', dateTime), 'a.occurred_at >= $'],
    [queryParam(c, 'to', dateTime), 'a.occurred_at < $'],
  ]
  for (const [value, condition] of filters) {
    if (value !== undefined) where.push(`${condition}${params.push(value)}`)
  }
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'audit'), 'a.occurred_at', 'a.id', 'desc', ['timestamptz', 'bigint'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, (tx) =>
    runPage(tx, {
      columns: `a.id, a.occurred_at AS "occurredAt", a.actor_id AS "actorId", a.action, a.entity_type AS "entityType",
        a.entity_id AS "entityId", a.details`,
      from: 'audit_log a',
      where,
      params,
      order: 'a.occurred_at DESC, a.id DESC',
      keys: [ts('a.occurred_at'), 'a.id::text'],
      sort: 'audit',
      limit,
    }))
  return c.json({ ...page, items: page.items.map((item) => ({ ...item, id: Number(item.id) })) })
})
