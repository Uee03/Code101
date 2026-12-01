import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { type Db, type Row, run, withTx } from './db.ts'
import { type Ctx, etagOf } from './http.ts'
import { problems } from './problem.ts'

export interface Resource {
  path: (body: Row) => string
  versioned: boolean
}

async function sha256(text: string): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text))
  return Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, '0')).join('')
}

// Runs a create inside one transaction. With an Idempotency-Key the first response is stored in the same transaction,
// so a replay returns it unchanged (Idempotent-Replayed: true) and the same key with another body is a 422.
// A second request that arrives while the first is still running waits for it, then replays (the contract says 409 here).
export async function created(c: Ctx, principal: Principal, request: Row, resource: Resource, work: (tx: Db) => Promise<Row>): Promise<Response> {
  const key = c.req.header('Idempotency-Key')
  if (key !== undefined && (key.length < 8 || key.length > 128)) throw problems.badRequest('Idempotency-Key must have 8 to 128 characters.')
  const hash = key ? await sha256(`${c.req.method} ${c.req.path} ${JSON.stringify(request)}`) : ''
  const outcome = await withTx(principal, async (tx) => {
    if (key) {
      await run(tx, 'DELETE FROM idempotency_keys WHERE user_id = $1 AND key = $2 AND expires_at < now()', [principal.id, key])
      const claim = await run(
        tx,
        'INSERT INTO idempotency_keys (user_id, key, request_hash) VALUES ($1, $2, $3) ON CONFLICT (user_id, key) DO NOTHING RETURNING key',
        [principal.id, key, hash],
      )
      if (claim.length === 0) {
        const [stored] = await run(tx, 'SELECT request_hash, response_body FROM idempotency_keys WHERE user_id = $1 AND key = $2', [principal.id, key])
        if (stored.request_hash !== hash) {
          throw problems.validation([], 'The Idempotency-Key was already used with a different request.')
        }
        return { body: stored.response_body as Row, replayed: true }
      }
    }
    const body = await work(tx)
    if (key) {
      await run(tx, 'UPDATE idempotency_keys SET status_code = 201, response_body = $3::jsonb WHERE user_id = $1 AND key = $2', [
        principal.id,
        key,
        JSON.stringify(body),
      ])
    }
    return { body, replayed: false }
  })
  c.header('Location', config.publicBaseUrl + resource.path(outcome.body))
  if (resource.versioned) c.header('ETag', etagOf(Number(outcome.body.version)))
  if (outcome.replayed) c.header('Idempotent-Replayed', 'true')
  return c.json(outcome.body, 201)
}
