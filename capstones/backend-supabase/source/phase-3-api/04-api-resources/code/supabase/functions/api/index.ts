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
