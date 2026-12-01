import { Hono } from 'hono'
import { type Access, needAccess, teamAccess } from '../access.ts'
import type { Principal } from '../auth.ts'
import { type Db, type Row, run, setClause, ts, withTx } from '../db.ts'
import { created } from '../idempotency.ts'
import {
  after, checkVersion, date, decodeCursor, type Env, etagOf, likePrefix, notModified, nullable, oneOf, optionalIfMatch, parseLimit, parseSort,
  queryParam, readJson, requireIfMatch, runPage, str, uuid, uuidParam, validate,
} from '../http.ts'
import { need, requireUser } from '../middleware.ts'
import { problems } from '../problem.ts'
import { loadProject } from './projects.ts'

export const tasks = new Hono<Env>()

const TASK_COLUMNS = `t.id, t.project_id AS "projectId", t.title, t.description, t.status, t.priority, t.assignee_id AS "assigneeId",
  to_char(t.due_date, 'YYYY-MM-DD') AS "dueDate", t.completed_at AS "completedAt", t.created_by AS "createdBy", t.version,
  t.created_at AS "createdAt", t.updated_at AS "updatedAt"`

const STATUSES = ['todo', 'in_progress', 'blocked', 'done', 'cancelled']
const PRIORITIES = ['low', 'medium', 'high', 'urgent']
const FIELDS = {
  title: str(1, 200),
  description: str(0, 10000),
  status: oneOf(...STATUSES),
  priority: oneOf(...PRIORITIES),
  assigneeId: nullable(uuid),
  dueDate: nullable(date),
}
const COLUMN_OF = { title: 'title', description: 'description', status: 'status', priority: 'priority', assigneeId: 'assignee_id', dueDate: 'due_date' }

async function loadTask(tx: Db, principal: Principal, taskId: string, minimum: 'member' | 'lead', lock = false): Promise<{ task: Row; teamId: string; access: Access }> {
  const [row] = await run(
    tx,
    `SELECT ${TASK_COLUMNS}, pr.team_id AS "teamId" FROM tasks t JOIN projects pr ON pr.id = t.project_id WHERE t.id = $1${lock ? ' FOR UPDATE OF t' : ''}`,
    [taskId],
  )
  if (!row) throw problems.notFound('The task')
  const access = needAccess(await teamAccess(tx, principal, row.teamId as string), 'The task', minimum)
  const { teamId, ...task } = row
  return { task, teamId: teamId as string, access }
}

async function assertAssignee(tx: Db, teamId: string, assigneeId: unknown): Promise<void> {
  if (typeof assigneeId !== 'string') return
  const member = await run(tx, 'SELECT 1 FROM team_members WHERE team_id = $1 AND user_id = $2', [teamId, assigneeId])
  if (member.length === 0) throw problems.validation([{ pointer: '/assigneeId', detail: 'must be a member of the team' }])
}

async function oneTask(tx: Db, taskId: string): Promise<Row> {
  const [task] = await run(tx, `SELECT ${TASK_COLUMNS} FROM tasks t WHERE t.id = $1`, [taskId])
  return task
}

tasks.get('/v1/projects/:projectId/tasks', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const projectId = uuidParam(c, 'projectId')
  const limit = parseLimit(c.req.query('limit'))
  const sort = parseSort(c.req.query('sort'), ['-createdAt', 'createdAt', 'dueDate'] as const, '-createdAt')
  const params: unknown[] = [projectId]
  const where = ['t.project_id = $1']
  for (const [name, column, allowed] of [['status', 't.status', STATUSES], ['priority', 't.priority', PRIORITIES]] as const) {
    const values = c.req.queries(name) ?? []
    if (values.some((value) => !allowed.includes(value))) throw problems.badRequest(`${name} must be one of ${allowed.join(', ')}.`)
    if (values.length) where.push(`${column} IN (${values.map((value) => `$${params.push(value)}`).join(', ')})`)
  }
  const assignee = queryParam(c, 'assigneeId', uuid)
  if (assignee) where.push(`t.assignee_id = $${params.push(assignee)}`)
  const before = queryParam(c, 'dueBefore', date)
  if (before) where.push(`t.due_date <= $${params.push(before)}::date`)
  const afterDate = queryParam(c, 'dueAfter', date)
  if (afterDate) where.push(`t.due_date >= $${params.push(afterDate)}::date`)
  const q = c.req.query('q')
  if (q) where.push(`lower(t.title) LIKE lower($${params.push(`%${likePrefix(q)}`)})`)
  const cursor = decodeCursor(c.req.query('cursor'), sort)
  let order: string
  let keys: [string, string]
  if (sort === 'dueDate') {
    // Tasks without a due date come last, so "after the cursor" has three cases.
    order = 't.due_date ASC NULLS LAST, t.id ASC'
    keys = [`to_char(t.due_date, 'YYYY-MM-DD')`, 't.id::text']
    if (cursor && cursor[0] === null) {
      where.push(`(t.due_date IS NULL AND t.id > $${params.push(cursor[1])}::uuid)`)
    } else if (cursor) {
      const due = params.push(cursor[0])
      const id = params.push(cursor[1])
      where.push(`(t.due_date > $${due}::date OR t.due_date IS NULL OR (t.due_date = $${due}::date AND t.id > $${id}::uuid))`)
    }
  } else {
    const dir = sort === 'createdAt' ? 'asc' : 'desc'
    order = `t.created_at ${dir}, t.id ${dir}`
    keys = [ts('t.created_at'), 't.id::text']
    const clause = after(params, cursor, 't.created_at', 't.id', dir, ['timestamptz', 'uuid'])
    if (clause) where.push(clause)
  }
  const page = await withTx(principal, async (tx) => {
    await loadProject(tx, principal, projectId, 'member')
    return await runPage(tx, { columns: TASK_COLUMNS, from: 'tasks t', where, params, order, keys, sort, limit })
  })
  return c.json(page)
})

tasks.post('/v1/projects/:projectId/tasks', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const projectId = uuidParam(c, 'projectId')
  const body = validate(
    await readJson(c),
    { title: FIELDS.title, description: FIELDS.description, priority: FIELDS.priority, assigneeId: FIELDS.assigneeId, dueDate: FIELDS.dueDate },
    ['title'],
  )
  return await created(c, principal, body, { path: (task) => `/v1/tasks/${task.id}`, versioned: true }, async (tx) => {
    const project = await loadProject(tx, principal, projectId, 'member')
    await assertAssignee(tx, project.teamId as string, body.assigneeId)
    const [made] = await run(
      tx,
      'INSERT INTO tasks (project_id, title, description, priority, assignee_id, due_date, created_by) VALUES ($1, $2, $3, $4, $5, $6, $7) RETURNING id',
      [projectId, body.title, body.description ?? '', body.priority ?? 'medium', body.assigneeId ?? null, body.dueDate ?? null, principal.id],
    )
    return await oneTask(tx, made.id as string)
  })
})

tasks.get('/v1/tasks/:taskId', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const { task } = await withTx(principal, (tx) => loadTask(tx, principal, taskId, 'member'))
  c.header('ETag', etagOf(Number(task.version)))
  if (notModified(c, Number(task.version))) return c.body(null, 304)
  return c.json(task)
})

tasks.patch('/v1/tasks/:taskId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const task = await withTx(principal, async (tx) => {
    const current = await loadTask(tx, principal, taskId, 'member', true)
    const expected = requireIfMatch(c)
    const body = validate(await readJson(c), FIELDS, [], 1)
    checkVersion(Number(current.task.version), expected, 'task')
    await assertAssignee(tx, current.teamId, body.assigneeId)
    const params: unknown[] = [taskId]
    await run(tx, `UPDATE tasks SET ${setClause(body, COLUMN_OF, params)} WHERE id = $1`, params)
    return await oneTask(tx, taskId)
  })
  c.header('ETag', etagOf(Number(task.version)))
  return c.json(task)
})

tasks.delete('/v1/tasks/:taskId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  await withTx(principal, async (tx) => {
    const current = await loadTask(tx, principal, taskId, 'lead', true)
    const expected = optionalIfMatch(c)
    if (expected !== null) checkVersion(Number(current.task.version), expected, 'task')
    await run(tx, 'DELETE FROM tasks WHERE id = $1', [taskId])
  })
  return c.body(null, 204)
})

// The two stored functions of the platform do the locking, the version check and the rule (TS404, TS409, TS412, TS422).
tasks.post('/v1/tasks/:taskId/complete', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const task = await withTx(principal, async (tx) => {
    await loadTask(tx, principal, taskId, 'member')
    const expected = requireIfMatch(c)
    const [row] = await run(tx, `SELECT ${TASK_COLUMNS} FROM complete_task($1, $2, $3) t`, [taskId, principal.id, expected])
    return row
  })
  c.header('ETag', etagOf(Number(task.version)))
  return c.json(task)
})

tasks.post('/v1/tasks/:taskId/reassign', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const task = await withTx(principal, async (tx) => {
    await loadTask(tx, principal, taskId, 'lead')
    const expected = requireIfMatch(c)
    const body = validate(await readJson(c), { assigneeId: nullable(uuid) }, ['assigneeId'])
    const [row] = await run(tx, `SELECT ${TASK_COLUMNS} FROM reassign_task($1, $2, $3, $4) t`, [taskId, body.assigneeId, principal.id, expected])
    return row
  })
  c.header('ETag', etagOf(Number(task.version)))
  return c.json(task)
})
