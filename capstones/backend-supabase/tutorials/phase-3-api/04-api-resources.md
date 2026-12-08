---
track: capstone
level: 201
phase: 3
phase_name: api
lesson: 04
title: "The API resources: projects, tasks, comments and the audit log"
time: 120 min
prerequisites: [capstone-backend-supabase-03]
versions: { supabase_cli: "3.5.0", deno: "2 (Edge Runtime)", hono: "4.13.23", postgres_js: "3.4.10" }
verified: not yet run
source: capstones/backend-supabase/source/phase-3-api/04-api-resources/
assets: []
---

# 04. The API resources: projects, tasks, comments and the audit log

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **implement** the remaining 15 operations of the contract: projects, tasks, comments and the audit log;
- **filter, sort and page** tasks, including a keyset cursor over a sort key that can be `NULL`;
- **call** the platform's stored functions `complete_task` and `reassign_task` and let their errors become 409 and 412;
- **explain** the order of checks (token, scope, team, `If-Match`, body, version, statement) and where each status comes from.

## Recap
1. What does `need('tasks:write')` check, and what is a 403 from it? <details><summary>Answer</summary>That the valid token carries the scope; a token without it gets 403. Roles and team membership are checked inside the handler.</details>
2. Why is the cursor built from `ts(...)` text and not from a JavaScript `Date`? <details><summary>Answer</summary>Postgres timestamps have microseconds, a `Date` only milliseconds; the cursor must carry the exact value or rows could be skipped or repeated.</details>
3. What makes an idempotent create safe against a retry? <details><summary>Answer</summary>The key and the stored answer are written in the same transaction as the create, so a retry replays the stored answer.</details>

## Why it matters
A library lends books (tasks) from shelves (projects) in branches (teams). The rules are not only "who may borrow": two people must not renew the same loan at the same time without noticing (ETag and `If-Match`), a returned book must not be returned twice (idempotent `complete`), and a long catalogue must be read page by page without losing one's place (keyset cursors). This chapter adds those rules on top of the core of chapter 03.

## What you will build
Four new route files and a changed `index.ts`:
- `routes/projects.ts`: list, create, read, patch, delete (5 operations);
- `routes/tasks.ts`: list with filters and three sort orders, create, read (with 304), patch, delete, `complete`, `reassign` (7 operations);
- `routes/comments.ts`: list, create, delete (3 operations);
- `routes/audit.ts`: the admin-only audit log (1 operation);
- two additions to `http.ts` (query parameter checks).

Expected end state (expected output, not yet run): all 27 operations answer; `POST /v1/tasks/<id>/complete` with a fresh `If-Match` returns the task with `status` `done` and the next version.

## Before you start
- Chapter 03 done, or unzip `packs/backend-supabase.zip` and open `backend-supabase/phase-3-api/04-api-resources/code` (the same phase folder as chapter 03: it holds both chapters; README, "Get the code").
- The stack and the proxy running as at the end of chapter 03 (Step 7 below shows the commands that start them).
- Tools, checked in a terminal: Docker Desktop running (`docker compose version`); `supabase --version` prints `3.5.0`; `python --version` prints `Python 3.10` or newer (Windows: `py --version`); `curl.exe --version` (macOS and Linux: `curl --version`) prints `curl 8...`; `deno --version` prints `deno 2...` only for the exercise.
- Time: 120 minutes. Two sittings: stop after Step 3.
- Source pack (optional): every new file is shown in full in this lesson. The finished code, the exercise starter and the solution are in your clone under `capstones/backend-supabase/source/phase-3-api/04-api-resources/`. Files unchanged from chapter 03 are not repeated, except the two small additions to `http.ts`.

## Steps
### Step 1. Two helpers in `http.ts`
Open `supabase/functions/api/http.ts` and replace the line `export const nullable = ...` by these lines (the rest of the file stays as in chapter 03).

**File: `supabase/functions/api/http.ts` (the changed region)**
```ts
export const nullable = (check: Check): Check => (value) => (value === null ? null : check(value))
export const dateTime: Check = (value) =>
  typeof value === 'string' && !Number.isNaN(Date.parse(value)) ? null : 'must be a date and time (ISO 8601)'

// A query parameter checked like a body field; a bad value is a 400 with the parameter named.
export function queryParam(c: Ctx, name: string, check: Check): string | undefined {
  const value = c.req.query(name)
  const problem = value === undefined ? null : check(value)
  if (problem) throw problems.badRequest(`${name} ${problem}.`)
  return value
}
```
`queryParam` reuses the body checks (`uuid`, `date`, `oneOf`) for query strings; a bad value is a 400 such as `assigneeId must be a UUID.`.

### Step 2. Projects
**File: `supabase/functions/api/routes/projects.ts`**
```ts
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
```
- `loadProject` is the project twin of `teamAccess`: it finds the project, then checks the caller's standing in the project's team. It is `export`ed because the task routes use it.
- The list hides archived projects unless `archived=true`; `NOT p.archived` is a fixed fragment of SQL, not user input.
- A duplicate `key` inside a team violates the platform's `UNIQUE (team_id, key)`; Postgres raises `23505`, `toApiError` makes it a 409.
- The project `key` pattern is the contract's: a capital letter, then 1 to 9 capital letters or digits.

### Step 3. Tasks
**File: `supabase/functions/api/routes/tasks.ts`**
```ts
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
```
Walk through it in the order a request meets it:
- **`TASK_COLUMNS`** renames columns to the contract's camelCase names in SQL, so rows can be returned as they are. `to_char(t.due_date, 'YYYY-MM-DD')` makes the due date a plain string: a JavaScript `Date` would turn it into a full timestamp. `FIELDS` is the validation spec of a task; `COLUMN_OF` maps JSON names to column names (`assigneeId` to `assignee_id`) for `setClause`.
- **`loadTask`** fetches the task together with its project's team (one join), takes a row lock when asked (`FOR UPDATE OF t`) and checks the caller's access (404 for strangers, 403 when lead rights are needed). Everything else starts with it.
- **List.** `c.req.queries('status')` returns every repetition of `?status=a&status=b`; each value is checked against the allowed list (400 otherwise), then turned into an `IN ($2, $3)` clause **with placeholders**. `dueBefore` and `dueAfter` are inclusive; `q` is a case-insensitive "contains" (`%` + the escaped text + `%`).
- **Sort `dueDate` and its cursor.** `ORDER BY t.due_date ASC NULLS LAST, t.id ASC`: tasks with a due date first, then the ones without. "After the cursor" has three cases: the last row had no due date (only rows without one and a larger id remain); otherwise a later date, **or** no date at all, **or** the same date with a larger id. The exercise below is exactly this function.
- **Create.** Body validated (`additionalProperties: false`, so an unknown field is 422), then inside `created` (chapter 03): the project must be visible to the caller, a non-null `assigneeId` must be a team member (`422` with pointer `/assigneeId`), and the row is inserted. The platform defaults `status` to `todo`.
- **Read.** `ETag` is always set; if `If-None-Match` equals it, the answer is `304` with no body.
- **Patch.** Order: access, `If-Match` presence (428), body (422), version (412), assignee check, `UPDATE`. A `status` of `done` makes the platform trigger stamp `completed_at`; any other status clears it. `null` in the merge patch clears `assigneeId` and `dueDate`.
- **Delete.** Team lead or admin; `If-Match` is optional here, but if present it must match.
- **`complete` and `reassign`** do not update by themselves: they call the platform's stored functions `complete_task(task, actor, expected_version)` and `reassign_task(task, assignee, actor, expected_version)`. The functions lock the row, compare the version (`TS412` becomes 412), apply the rule (`TS409` for a cancelled task becomes 409; an assignee outside the team is `TS422`, 422) and set the actor for the audit trigger. `FROM complete_task(...) t` lets the same column list read the function's row.

### Step 4. Comments
**File: `supabase/functions/api/routes/comments.ts`**
```ts
import { Hono } from 'hono'
import { needAccess, teamAccess } from '../access.ts'
import type { Principal } from '../auth.ts'
import { type Db, run, ts, withTx } from '../db.ts'
import { created } from '../idempotency.ts'
import { after, decodeCursor, type Env, parseLimit, readJson, runPage, str, uuidParam, validate } from '../http.ts'
import { need, requireUser } from '../middleware.ts'
import { problems } from '../problem.ts'

export const comments = new Hono<Env>()

const COMMENT_COLUMNS = `c.id, c.task_id AS "taskId",
  json_build_object('id', u.id, 'username', u.username, 'displayName', u.display_name) AS author, c.body, c.created_at AS "createdAt"`
const COMMENT_FROM = 'comments c JOIN users u ON u.id = c.author_id'

// The team of a task, after the access check (404 for strangers).
async function taskTeam(tx: Db, principal: Principal, taskId: string) {
  const [row] = await run(tx, 'SELECT pr.team_id AS "teamId" FROM tasks t JOIN projects pr ON pr.id = t.project_id WHERE t.id = $1', [taskId])
  if (!row) throw problems.notFound('The task')
  return needAccess(await teamAccess(tx, principal, row.teamId as string), 'The task')
}

comments.get('/v1/tasks/:taskId/comments', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = [taskId]
  const where = ['c.task_id = $1']
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'comments'), 'c.created_at', 'c.id', 'asc', ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, async (tx) => {
    await taskTeam(tx, principal, taskId)
    return await runPage(tx, {
      columns: COMMENT_COLUMNS,
      from: COMMENT_FROM,
      where,
      params,
      order: 'c.created_at, c.id',
      keys: [ts('c.created_at'), 'c.id::text'],
      sort: 'comments',
      limit,
    })
  })
  return c.json(page)
})

comments.post('/v1/tasks/:taskId/comments', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const taskId = uuidParam(c, 'taskId')
  const body = validate(await readJson(c), { body: str(1, 2000) }, ['body'])
  return await created(c, principal, body, { path: (comment) => `/v1/comments/${comment.id}`, versioned: false }, async (tx) => {
    await taskTeam(tx, principal, taskId)
    const [made] = await run(tx, 'INSERT INTO comments (task_id, author_id, body) VALUES ($1, $2, $3) RETURNING id', [taskId, principal.id, body.body])
    const [comment] = await run(tx, `SELECT ${COMMENT_COLUMNS} FROM ${COMMENT_FROM} WHERE c.id = $1`, [made.id])
    return comment
  })
})

// The author, a team lead or an admin may delete a comment.
comments.delete('/v1/comments/:commentId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const commentId = uuidParam(c, 'commentId')
  await withTx(principal, async (tx) => {
    const [row] = await run(
      tx,
      `SELECT c.author_id AS "authorId", pr.team_id AS "teamId" FROM comments c
         JOIN tasks t ON t.id = c.task_id JOIN projects pr ON pr.id = t.project_id WHERE c.id = $1`,
      [commentId],
    )
    if (!row) throw problems.notFound('The comment')
    const access = needAccess(await teamAccess(tx, principal, row.teamId as string), 'The comment')
    if (row.authorId !== principal.id && access === 'member') throw problems.forbidden('Only the author, a team lead or an admin may delete a comment.')
    await run(tx, 'DELETE FROM comments WHERE id = $1', [commentId])
  })
  return c.body(null, 204)
})
```
`json_build_object(...) AS author` makes Postgres build the nested `author` object of the contract's `Comment`; postgres.js parses `json` values for you. Comments are listed oldest first (`created_at, id`). Deleting needs the author, a team lead or an admin: `access === 'member'` and not the author is a 403.

### Step 5. The audit log
**File: `supabase/functions/api/routes/audit.ts`**
```ts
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
```
The audit log needs the scope `tasks:admin` **and** the admin role. The platform's triggers wrote the entries (the actor from `app.current_user_id`, set in `withTx`); the API only reads them. The `id` is a `bigint` column: postgres.js returns it as a string (a JavaScript number cannot hold every bigint), so the response converts it to a number, which the contract declares (`int64`).

### Step 6. Mount the new routes
**File: `supabase/functions/api/index.ts`**
```ts
import { Hono } from 'hono'
import { errorResponse, notFoundResponse } from './errors.ts'
import type { Env } from './http.ts'
import { authenticate, cors, rateLimit, trace } from './middleware.ts'
import { platform } from './routes/platform.ts'
import { teams } from './routes/teams.ts'
import { projects } from './routes/projects.ts'
import { tasks } from './routes/tasks.ts'
import { comments } from './routes/comments.ts'
import { audit } from './routes/audit.ts'

// Supabase routes /functions/v1/api/* to this function and keeps the function name in the path, so every route lives under /api.
const app = new Hono<Env>().basePath('/api')

app.use('*', trace, cors, authenticate, rateLimit)
app.route('/', platform)
app.route('/', teams)
app.route('/', projects)
app.route('/', tasks)
app.route('/', comments)
app.route('/', audit)

app.onError((error, c) => errorResponse(c, error))
app.notFound((c) => notFoundResponse(c, app))

export default { fetch: app.fetch }
```
Saved files are not guaranteed to be reloaded by a running stack (`policy = "per_worker"`, see chapter 03 Step 1), so Step 7 restarts it.

### Step 7. Restart, predict, then use the API
**Restart the stack so the Edge Runtime loads the new files.** The same block also starts everything from a clean folder (the pack); each command is safe to run again:
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase stop
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
```
Expected (typical, as in chapter 03; with an existing key and users the lines say `kept ...` and `exists  alice (...)`):
```text
wrote supabase/signing_keys.json with 1 ES256 key (git-ignored, never commit it)
mode supabase: copied .env.supabase.example to .env; restart the stack (supabase stop, supabase start)
...
fixture users ready: 3
```
Smoke check that the new routes are mounted and the old ones still answer: a method that does not exist on a known path must give 405 with an `Allow` header.

**PowerShell**
```powershell
curl.exe -s -i -X PUT http://127.0.0.1:8000/v1/me
```
**bash**
```bash
curl -s -i -X PUT http://127.0.0.1:8000/v1/me
```
Expected (derived): `HTTP/1.1 405 Method Not Allowed`, `Allow: GET` and `Content-Type: application/problem+json`.

**Predict before you run.** With alice's token, `GET .../tasks?status=todo&status=blocked&sort=dueDate` on the project `9a000000-0000-4000-8000-000000000001` (Platform Launch): which tasks come back, and in which order? (Look at the seed: task 04 is `todo` with a due date, task 05 is `blocked` without one.)

## Run it
First check that the proxy and the function answer (no token needed):

**PowerShell**
```powershell
curl.exe -s http://127.0.0.1:8000/health
```
**bash**
```bash
curl -s http://127.0.0.1:8000/health
```
Expected output (typical; not yet run):
```text
{"status":"ok","version":"1.0.0","database":"up"}
```
Run the token block of the [README, "Get a token and call the API by hand"](../../README.md#get-a-token-and-call-the-api-by-hand) in your terminal: it sets `$KEY`, alice's `$ALICE` and bob's `$BOB`. Then list the open tasks of the project Platform Launch as alice, one per page:

**PowerShell**
```powershell
$P = '9a000000-0000-4000-8000-000000000001'
$page = curl.exe -s "http://127.0.0.1:8000/v1/projects/$P/tasks?status=todo&status=blocked&sort=dueDate&limit=1" -H "Authorization: Bearer $ALICE"
$page
```
**bash**
```bash
P=9a000000-0000-4000-8000-000000000001
PAGE=$(curl -s "http://127.0.0.1:8000/v1/projects/$P/tasks?status=todo&status=blocked&sort=dueDate&limit=1" -H "Authorization: Bearer $ALICE")
echo "$PAGE"
```
Expected (derived from the seed; times differ):
```text
{"items":[{"id":"7a500000-0000-4000-8000-000000000004","projectId":"9a000000-0000-4000-8000-000000000001","title":"Run the conformance script","description":"All checks green on every backend.","status":"todo","priority":"medium","assigneeId":null,"dueDate":"2027-02-19","completedAt":null,"createdBy":"b0b00000-0000-4000-8000-000000000002","version":1,"createdAt":"<time>","updatedAt":"<time>"}],"page":{"limit":1,"nextCursor":"<opaque text>"}}
```
Now take `nextCursor` out of that answer and ask for the next page. The cursor is base64url text, so it needs no URL encoding:

**PowerShell**
```powershell
$CURSOR = ($page | ConvertFrom-Json).page.nextCursor
curl.exe -s "http://127.0.0.1:8000/v1/projects/$P/tasks?status=todo&status=blocked&sort=dueDate&limit=1&cursor=$CURSOR" -H "Authorization: Bearer $ALICE"
```
**bash**
```bash
CURSOR=$(echo "$PAGE" | python3 -c "import sys,json;print(json.load(sys.stdin)['page']['nextCursor'])")
curl -s "http://127.0.0.1:8000/v1/projects/$P/tasks?status=todo&status=blocked&sort=dueDate&limit=1&cursor=$CURSOR" -H "Authorization: Bearer $ALICE"
```
Expected: the task `Add rate limiting` (`dueDate` null) and `"nextCursor":null`. The task **without** a due date came last, and the cursor crossed the `NULL` boundary without repeating or skipping a row.

Complete a task as bob (a member of the Platform Team), with the ETag you read. `$T` is the task `Run the conformance script`.

**PowerShell** (the header value contains double quotes, which Windows PowerShell 5.1 and PowerShell 7 pass to `curl.exe` differently; so the two headers are written to small files and read with `-H "@file"`, which works in both)
```powershell
$T = '7a500000-0000-4000-8000-000000000004'
Set-Content -Path if-match-1.txt -Value 'If-Match: "1"' -Encoding ascii
Set-Content -Path if-match-2.txt -Value 'If-Match: "2"' -Encoding ascii
curl.exe -s -i "http://127.0.0.1:8000/v1/tasks/$T" -H "Authorization: Bearer $BOB"
curl.exe -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB" -H "@if-match-1.txt"
curl.exe -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB" -H "@if-match-1.txt"
curl.exe -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB"
'{"assigneeId":null}' | curl.exe -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/reassign" -H "Authorization: Bearer $BOB" -H "@if-match-2.txt" -H "Content-Type: application/json" --data-binary "@-"
Remove-Item if-match-1.txt, if-match-2.txt
```
**bash**
```bash
T=7a500000-0000-4000-8000-000000000004
curl -s -i "http://127.0.0.1:8000/v1/tasks/$T" -H "Authorization: Bearer $BOB"
curl -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB" -H 'If-Match: "1"'
curl -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB" -H 'If-Match: "1"'
curl -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/complete" -H "Authorization: Bearer $BOB"
curl -s -i -X POST "http://127.0.0.1:8000/v1/tasks/$T/reassign" -H "Authorization: Bearer $BOB" -H 'If-Match: "2"' -H "Content-Type: application/json" -d '{"assigneeId":null}'
```
Expected (derived from the code and `schema.sql`):
1. `200` with `ETag: "1"` and `"status":"todo"`.
2. `200`, `ETag: "2"`, `"status":"done"` and `"completedAt"` set: the platform trigger bumped the version.
3. `412` problem of type `.../precondition-failed`; its `detail` is the message of the stored function, typically `task changed (current version 2)`.
4. `428` problem `precondition-required` (no `If-Match`).
5. `403` problem: bob is a plain member, `reassign` is for team leads and admins.

Last, the audit trail (alice only):

**PowerShell**
```powershell
curl.exe -s "http://127.0.0.1:8000/v1/audit-log?entityType=task&entityId=$T&limit=5" -H "Authorization: Bearer $ALICE"
curl.exe -s -i "http://127.0.0.1:8000/v1/audit-log" -H "Authorization: Bearer $BOB"
```
**bash**
```bash
curl -s "http://127.0.0.1:8000/v1/audit-log?entityType=task&entityId=$T&limit=5" -H "Authorization: Bearer $ALICE"
curl -s -i "http://127.0.0.1:8000/v1/audit-log" -H "Authorization: Bearer $BOB"
```
Expected: the first answer lists the newest entry first: `action` `update`, `actorId` bob's id, `details` containing `"status":"done"` and `completedAt`; the second is `403` (bob lacks the scope `tasks:admin`).

To get the seed back, run `supabase db reset` and then `python scripts/create_fixture_users.py` (the reset empties Auth).

## How it works
1. **One order of checks everywhere** (it is in the TDD, section 6): token (401), scope (403), team access (404 for strangers, 403 for too little rights), `If-Match` presence (428), body (415, 413, 400, 422), version (412), then the statement (409 and friends). Because the order is the same in every handler, a client can predict the answer.
2. **Where the rules live.** The business rules live in the database: the version trigger, `complete_task`, `reassign_task`, the check constraints. The function adds what only an HTTP layer knows: who is calling, which team, which header.
3. **Optimistic concurrency.** Nobody holds a lock while a person edits a form. The `ETag` records "which version did you read?"; `If-Match` sends it back; a mismatch is a 412 and the client reloads. `SELECT ... FOR UPDATE` only holds the row for the few milliseconds of the request.
4. **Misconception:** "`PATCH` replaces the task". It is a **JSON Merge Patch**: absent fields stay, `null` clears `assigneeId` and `dueDate`.
5. **Misconception:** "offset paging is the same thing". With offset, a row inserted between two requests shifts every later page; a keyset cursor does not move.

## Try it
**Rung 1, guided.** Write the `dueDate` keyset condition as a pure function and run it with Deno. Create a folder `try04` next to `tasksteams-supabase`, save the file below in it as `keyset.ts` (or copy `exercise/starter/keyset.ts` from your clone), and fill the three TODOs. Run it inside `try04` with `deno run keyset.ts`.

**File: `exercise/starter/keyset.ts`**
```ts
// Exercise 04: the keyset condition for "sort=dueDate" (due date ascending, tasks without a due date last). Run with: deno run keyset.ts

export function afterDue(cursor: [string | null, string] | null): string {
  // TODO 1: no cursor means no condition: return 'TRUE'
  // TODO 2: the last row had no due date (cursor[0] is null): only rows without a due date and a larger id remain
  //         return "due IS NULL AND id > '<id>'"
  // TODO 3: otherwise return "due > '<d>' OR due IS NULL OR (due = '<d>' AND id > '<id>')"
  return ''
}

if (import.meta.main) {
  console.log(afterDue(null))
  console.log(afterDue([null, 'b']))
  console.log(afterDue(['2027-01-15', 'a']))
}
```
Goal: three lines, `TRUE`, then the condition for a null due date, then the condition for `2027-01-15` and id `a`.

**Rung 2, change.** Add `sort=-dueDate` (due date descending, still no due date last). Which comparison signs change, and does `NULLS LAST` stay? Write `afterDueDesc` and test it with the same three inputs.

**Rung 3, stretch (optional).** Add a filter `completed=true|false` to the task list without a new index. Decide: a query parameter or a status filter? What would a partial index on `(project_id, id) WHERE status = 'done'` cost on writes? No single answer.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/keyset.ts`**
```ts
// Exercise 04: the keyset condition for "sort=dueDate" (due date ascending, tasks without a due date last). Run with: deno run keyset.ts

export function afterDue(cursor: [string | null, string] | null): string {
  if (!cursor) return 'TRUE'
  const [due, id] = cursor
  if (due === null) return `due IS NULL AND id > '${id}'`
  return `due > '${due}' OR due IS NULL OR (due = '${due}' AND id > '${id}')`
}

if (import.meta.main) {
  console.log(afterDue(null))
  console.log(afterDue([null, 'b']))
  console.log(afterDue(['2027-01-15', 'a']))
}
```
Expected output:
```text
TRUE
due IS NULL AND id > 'b'
due > '2027-01-15' OR due IS NULL OR (due = '2027-01-15' AND id > 'a')
```
After a row **with** a date come later dates, then all rows without a date (they sort last), and rows with the same date but a larger id. After a row **without** a date only the other rows without a date and a larger id remain. (The real code uses `$n` placeholders instead of quoted values.)
</details>

## Check yourself
1. Which status does `PATCH /v1/tasks/{id}` return when `If-Match` is missing, and which when it is stale? <details><summary>Answer</summary>428 `precondition-required` when missing, 412 `precondition-failed` when stale.</details>
2. Why does `complete` call a stored function instead of an `UPDATE`? <details><summary>Answer</summary>The function locks the row, checks the version and the cancelled-task rule, and sets the actor, and every backend of the family shares it, so the rule exists once.</details>
3. A member (not a lead) calls `POST /v1/tasks/{id}/reassign`. Status? <details><summary>Answer</summary>403: reassign needs a team lead or an admin; a stranger would get 404.</details>
4. **Predict:** `GET .../tasks?sort=dueDate&limit=2` on a project with three tasks without a due date. What are the two answers' `nextCursor` values? <details><summary>Answer</summary>The first page has a cursor (a third row exists); the second page ends the list, so its `nextCursor` is `null`. The cursor of the first page has `null` as its first key, which selects the "no due date" branch.</details>
5. **Find the bug:** a developer builds the status filter as `` `t.status IN ('${values.join("','")}')` ``. What is wrong? <details><summary>Answer</summary>User text is inside the SQL string (injection), and the allowed-values check is the only protection; the project's code uses `$n` placeholders for every value.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `415` with `The Content-Type must be application/json ...` | The request has a body but no JSON `Content-Type` | add `-H "Content-Type: application/json"` (for `PATCH` also `application/merge-patch+json` works) |
| `428` on `complete` | `If-Match` missing | send the `ETag` you read, quotes included: `-H 'If-Match: "1"'` |
| `400` with `If-Match must be a quoted version such as "3".` | the value has no quotes (`If-Match: 3`) | quote it; in PowerShell use the header-file form of "Run it" |
| `422` with `errors[0].pointer` `/foo` | an unknown field in the body | remove it: the contract forbids extra fields |
| `404` for a project you know exists | you are not a member of its team | use alice (admin) or a member |
| `PATCH` answers `200` but the version did not change | the new values equal the old ones; the trigger only bumps on a real change | change a value |
| `permission denied for function complete_task` in the log | `tasks_app` lost its `EXECUTE` | grant it again in a migration |

## Best practice
Make every state change conditional on the version the client saw (`ETag` and `If-Match`), and let the database own the rule and the lock, so two clients can never overwrite each other silently. Source: RFC 9110, section 13.1.1 "If-Match" https://www.rfc-editor.org/rfc/rfc9110#field.if-match

## Going further
- Supabase docs on [database functions](https://supabase.com/docs/guides/database/functions) and [triggers](https://supabase.com/docs/guides/database/postgres/triggers) explain why the rules sit in the database.
- The platform [chapter 04](../../../platform/tutorials/phase-4-conformance/04-conformance-script.md) lists what each conformance check expects; chapter 05 of this capstone runs it.

## Summary
- You implemented projects, tasks, comments and the audit log, completing all 27 operations.
- You filtered, sorted and paged tasks, including a keyset cursor across `NULL` due dates.
- You called `complete_task` and `reassign_task` and mapped their errors to 409 and 412.
- You explained the fixed order of checks that gives every status code its place.

## Next lesson
05. Conformance in two token modes and the client switch: run the platform's 18 checks against this backend, with Supabase Auth tokens and with Keycloak tokens, and point every client capstone at port 8000.
