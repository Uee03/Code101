import { Hono } from 'hono'
import { needAccess, requireAdmin, teamAccess } from '../access.ts'
import { run, setClause, ts, withTx } from '../db.ts'
import { created } from '../idempotency.ts'
import {
  after, checkVersion, decodeCursor, type Env, etagOf, likePrefix, oneOf, parseLimit, parseSort, readJson, requireIfMatch, runPage, str, uuid,
  uuidParam, validate,
} from '../http.ts'
import { need, requireUser } from '../middleware.ts'
import { problems } from '../problem.ts'

export const teams = new Hono<Env>()

const TEAM_COLUMNS = `t.id, t.name, t.description, (SELECT count(*)::int FROM team_members m WHERE m.team_id = t.id) AS "memberCount",
  t.created_by AS "createdBy", t.version, t.created_at AS "createdAt", t.updated_at AS "updatedAt"`
const MEMBER_COLUMNS = `m.user_id AS "userId", u.username, u.display_name AS "displayName", m.role, m.joined_at AS "joinedAt"`
const MEMBER_FROM = 'team_members m JOIN users u ON u.id = m.user_id'

teams.get('/v1/teams', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const limit = parseLimit(c.req.query('limit'))
  const sort = parseSort(c.req.query('sort'), ['-createdAt', 'createdAt'] as const, '-createdAt')
  const dir = sort === 'createdAt' ? 'asc' : 'desc'
  const params: unknown[] = []
  const where: string[] = []
  if (!principal.isAdmin) {
    where.push(`EXISTS (SELECT 1 FROM team_members m WHERE m.team_id = t.id AND m.user_id = $${params.push(principal.id)})`)
  }
  const q = c.req.query('q')
  if (q) where.push(`lower(t.name) LIKE lower($${params.push(likePrefix(q))})`)
  const cursor = after(params, decodeCursor(c.req.query('cursor'), sort), 't.created_at', 't.id', dir, ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, (tx) =>
    runPage(tx, {
      columns: TEAM_COLUMNS,
      from: 'teams t',
      where,
      params,
      order: `t.created_at ${dir}, t.id ${dir}`,
      keys: [ts('t.created_at'), 't.id::text'],
      sort,
      limit,
    }))
  return c.json(page)
})

teams.post('/v1/teams', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  requireAdmin(principal)
  const body = validate(await readJson(c), { name: str(1, 80), description: str(0, 500), leadUserId: uuid }, ['name'])
  return await created(c, principal, body, { path: (team) => `/v1/teams/${team.id}`, versioned: true }, async (tx) => {
    const [made] = await run(tx, 'SELECT id FROM create_team($1, $2, $3, $4)', [body.name, body.description ?? '', body.leadUserId ?? principal.id, principal.id])
    const [team] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [made.id])
    return team
  })
})

teams.get('/v1/teams/:teamId', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const team = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team')
    const [row] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [teamId])
    return row
  })
  c.header('ETag', etagOf(Number(team.version)))
  return c.json(team)
})

teams.patch('/v1/teams/:teamId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const team = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const expected = requireIfMatch(c)
    const body = validate(await readJson(c), { name: str(1, 80), description: str(0, 500) }, [], 1)
    const [current] = await run(tx, 'SELECT version FROM teams WHERE id = $1 FOR UPDATE', [teamId])
    checkVersion(Number(current.version), expected, 'team')
    const params: unknown[] = [teamId]
    await run(tx, `UPDATE teams SET ${setClause(body, { name: 'name', description: 'description' }, params)} WHERE id = $1`, params)
    const [row] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [teamId])
    return row
  })
  c.header('ETag', etagOf(Number(team.version)))
  return c.json(team)
})

teams.delete('/v1/teams/:teamId', need('tasks:admin'), async (c) => {
  const principal = requireUser(c)
  requireAdmin(principal)
  const teamId = uuidParam(c, 'teamId')
  const removed = await withTx(principal, (tx) => run(tx, 'DELETE FROM teams WHERE id = $1 RETURNING id', [teamId]))
  if (removed.length === 0) throw problems.notFound('The team')
  return c.body(null, 204)
})

// Members ------------------------------------------------------------------------

teams.get('/v1/teams/:teamId/members', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = [teamId]
  const where = ['m.team_id = $1']
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'members'), 'm.joined_at', 'm.user_id', 'asc', ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team')
    return await runPage(tx, {
      columns: MEMBER_COLUMNS,
      from: MEMBER_FROM,
      where,
      params,
      order: 'm.joined_at, m.user_id',
      keys: [ts('m.joined_at'), 'm.user_id::text'],
      sort: 'members',
      limit,
    })
  })
  return c.json(page)
})

teams.put('/v1/teams/:teamId/members/:userId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const userId = uuidParam(c, 'userId')
  const result = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const body = validate(await readJson(c), { role: oneOf('lead', 'member') }, ['role'])
    const user = await run(tx, 'SELECT 1 FROM users WHERE id = $1', [userId])
    if (user.length === 0) throw problems.notFound('The user')
    const rows = await run(tx, 'SELECT user_id, role FROM team_members WHERE team_id = $1 FOR UPDATE', [teamId])
    const existing = rows.find((row) => row.user_id === userId)
    const leads = rows.filter((row) => row.role === 'lead').length
    if (existing?.role === 'lead' && body.role === 'member' && leads === 1) throw problems.conflict('A team needs at least one lead.', 'last_lead')
    await run(
      tx,
      'INSERT INTO team_members (team_id, user_id, role) VALUES ($1, $2, $3) ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role',
      [teamId, userId, body.role],
    )
    const [member] = await run(tx, `SELECT ${MEMBER_COLUMNS} FROM ${MEMBER_FROM} WHERE m.team_id = $1 AND m.user_id = $2`, [teamId, userId])
    return { member, inserted: !existing }
  })
  return c.json(result.member, result.inserted ? 201 : 200)
})

teams.delete('/v1/teams/:teamId/members/:userId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const userId = uuidParam(c, 'userId')
  await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const rows = await run(tx, 'SELECT user_id, role FROM team_members WHERE team_id = $1 FOR UPDATE', [teamId])
    const existing = rows.find((row) => row.user_id === userId)
    if (!existing) throw problems.notFound('The member')
    if (existing.role === 'lead' && rows.filter((row) => row.role === 'lead').length === 1) {
      throw problems.conflict('The last lead of a team cannot be removed.', 'last_lead')
    }
    await run(tx, 'DELETE FROM team_members WHERE team_id = $1 AND user_id = $2', [teamId, userId])
  })
  return c.body(null, 204)
})
