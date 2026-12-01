import { Hono } from 'hono'
import { needAccess, teamAccess } from '../access.ts'
import { type Db, type Row, run, setClause, ts, withTx } from '../db.ts'
import type { Principal } from '../auth.ts'
import { created } from '../idempotency.ts'
import {
  after, bool, checkVersion, decodeCursor, type Env, etagOf, parseLimit, parseSort, pattern, readJson, requireIfMatch, runPage, str, uuidParam,
  validate,
} from '../http.ts'
import { need, requireUser } from '../middleware.ts'
import { problems } from '../problem.ts'

export const projects = new Hono<Env>()

export const PROJECT_COLUMNS = `p.id, p.team_id AS "teamId", p.key, p.name, p.description, p.archived, p.version,
  p.created_at AS "createdAt", p.updated_at AS "updatedAt"`

// The project, after the team check: strangers get 404, a member who needs lead rights gets 403.
export async function loadProject(tx: Db, principal: Principal, projectId: string, minimum: 'member' | 'lead', lock = false): Promise<Row> {
  const [project] = await run(tx, `SELECT ${PROJECT_COLUMNS} FROM projects p WHERE p.id = $1${lock ? ' FOR UPDATE' : ''}`, [projectId])
  if (!project) throw problems.notFound('The project')
  needAccess(await teamAccess(tx, principal, project.teamId as string), 'The project', minimum)
  return project
}

projects.get('/v1/teams/:teamId/projects', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const limit = parseLimit(c.req.query('limit'))
  const sort = parseSort(c.req.query('sort'), ['-createdAt', 'createdAt'] as const, '-createdAt')
  const dir = sort === 'createdAt' ? 'asc' : 'desc'
  const params: unknown[] = [teamId]
  const where = ['p.team_id = $1']
  if (c.req.query('archived') !== 'true') where.push('NOT p.archived')
  const cursor = after(params, decodeCursor(c.req.query('cursor'), sort), 'p.created_at', 'p.id', dir, ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team')
    return await runPage(tx, {
      columns: PROJECT_COLUMNS,
      from: 'projects p',
      where,
      params,
      order: `p.created_at ${dir}, p.id ${dir}`,
      keys: [ts('p.created_at'), 'p.id::text'],
      sort,
      limit,
    })
  })
  return c.json(page)
})

projects.post('/v1/teams/:teamId/projects', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const body = validate(
    await readJson(c),
    {
      key: pattern(/^[A-Z][A-Z0-9]{1,9}$/, 'must be 2 to 10 capital letters or digits, starting with a letter'),
      name: str(1, 120),
      description: str(0, 2000),
    },
    ['key', 'name'],
  )
  return await created(c, principal, body, { path: (project) => `/v1/projects/${project.id}`, versioned: true }, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const [made] = await run(
      tx,
      'INSERT INTO projects (team_id, key, name, description, created_by) VALUES ($1, $2, $3, $4, $5) RETURNING id',
      [teamId, body.key, body.name, body.description ?? '', principal.id],
    )
    const [project] = await run(tx, `SELECT ${PROJECT_COLUMNS} FROM projects p WHERE p.id = $1`, [made.id])
    return project
  })
})

projects.get('/v1/projects/:projectId', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const projectId = uuidParam(c, 'projectId')
  const project = await withTx(principal, (tx) => loadProject(tx, principal, projectId, 'member'))
  c.header('ETag', etagOf(Number(project.version)))
  return c.json(project)
})

projects.patch('/v1/projects/:projectId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const projectId = uuidParam(c, 'projectId')
  const project = await withTx(principal, async (tx) => {
    const current = await loadProject(tx, principal, projectId, 'lead', true)
    const expected = requireIfMatch(c)
    const body = validate(await readJson(c), { name: str(1, 120), description: str(0, 2000), archived: bool }, [], 1)
    checkVersion(Number(current.version), expected, 'project')
    const params: unknown[] = [projectId]
    await run(tx, `UPDATE projects SET ${setClause(body, { name: 'name', description: 'description', archived: 'archived' }, params)} WHERE id = $1`, params)
    const [row] = await run(tx, `SELECT ${PROJECT_COLUMNS} FROM projects p WHERE p.id = $1`, [projectId])
    return row
  })
  c.header('ETag', etagOf(Number(project.version)))
  return c.json(project)
})

projects.delete('/v1/projects/:projectId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const projectId = uuidParam(c, 'projectId')
  await withTx(principal, async (tx) => {
    await loadProject(tx, principal, projectId, 'lead')
    await run(tx, 'DELETE FROM projects WHERE id = $1', [projectId])
  })
  return c.body(null, 204)
})
