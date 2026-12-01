import postgres from 'postgres'
import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { ApiError, problems } from './problem.ts'

export type Row = Record<string, unknown>
export type Db = postgres.Sql

export const sql = postgres(config.databaseUrl, {
  max: 5,
  prepare: false, // the hosted transaction pooler (Supavisor) does not support prepared statements
  idle_timeout: 20,
  connect_timeout: 10,
  onnotice: () => {},
})

// Every statement in this API is static text with $1, $2 ... placeholders: user input only ever travels as a parameter.
export function run(db: Db, text: string, params: unknown[] = []): Promise<Row[]> {
  return db.unsafe(text, params as never[]) as unknown as Promise<Row[]>
}

// One transaction per request. The acting user is set for the audit trigger, and the user row exists after this point.
export async function withTx<T>(principal: Principal | null, work: (tx: Db) => Promise<T>): Promise<T> {
  const result = await sql.begin(async (tx) => {
    if (principal) {
      await run(tx, "SELECT set_config('app.current_user_id', $1, true)", [principal.id])
      await run(tx, 'SELECT id FROM ensure_user($1, $2, $3, $4)', [principal.id, principal.username, principal.email, principal.displayName])
    }
    return await work(tx)
  })
  return result as unknown as T
}

// A timestamp as text with microseconds, the exact value a keyset cursor must carry (a JavaScript Date keeps milliseconds only).
export const ts = (column: string): string => `to_char(${column} AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"')`

// SET a = $2, b = $3 for the keys of a validated body; column names come from the map, never from the client.
export function setClause(body: Row, columns: Record<string, string>, params: unknown[]): string {
  return Object.keys(body)
    .map((key) => `${columns[key]} = $${params.push(body[key])}`)
    .join(', ')
}

const UNAVAILABLE = ['CONNECTION_CLOSED', 'CONNECTION_ENDED', 'CONNECTION_DESTROYED', 'CONNECT_TIMEOUT', 'ECONNREFUSED', 'ENOTFOUND', 'ETIMEDOUT']

// SQLSTATE to problem: the custom codes come from the platform's stored functions (TS404, TS409, TS412, TS422).
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  const { code, message } = (error ?? {}) as { code?: string; message?: string }
  switch (code) {
    case 'TS404': return new ApiError(404, 'not-found', message ?? 'Not found.')
    case 'TS409': return problems.conflict(message ?? 'The request conflicts with the current state.')
    case 'TS412': return problems.preconditionFailed(message ?? 'The resource changed.')
    case 'TS422': return problems.validation([], message ?? 'One or more fields are invalid.')
    case '23505': return problems.conflict('A resource with the same name or key already exists.')
    case '23503':
    case '23514':
    case '22001':
      return problems.validation([], 'A value is missing, too long or refers to something that does not exist.')
  }
  if ((code && (UNAVAILABLE.includes(code) || code.startsWith('08') || code === '57P01' || code === '57P03'))) return problems.unavailable()
  return problems.internal()
}
