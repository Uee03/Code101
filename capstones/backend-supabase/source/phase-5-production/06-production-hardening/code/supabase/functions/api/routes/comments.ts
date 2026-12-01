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
