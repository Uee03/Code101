import type { Context } from 'hono'
import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { type Db, type Row, run } from './db.ts'
import { problems, type FieldError } from './problem.ts'

export type Env = { Variables: { principal: Principal | null; authError: string; traceId: string } }
export type Ctx = Context<Env>

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function uuidParam(c: Ctx, name: string): string {
  const value = c.req.param(name) ?? ''
  if (!UUID.test(value)) throw problems.badRequest(`${name} must be a UUID.`)
  return value
}

// Request bodies -------------------------------------------------------------

export async function readJson(c: Ctx): Promise<Row> {
  const type = (c.req.header('Content-Type') ?? '').split(';')[0].trim().toLowerCase()
  if (type !== 'application/json' && type !== 'application/merge-patch+json') throw problems.unsupportedMediaType()
  if (Number(c.req.header('Content-Length') ?? '0') > config.maxBodyBytes) throw problems.tooLarge()
  const text = await c.req.text()
  if (new TextEncoder().encode(text).length > config.maxBodyBytes) throw problems.tooLarge()
  let value: unknown
  try {
    value = JSON.parse(text)
  } catch {
    throw problems.badRequest('The body is not valid JSON.')
  }
  if (typeof value !== 'object' || value === null || Array.isArray(value)) throw problems.badRequest('The body must be a JSON object.')
  return value as Row
}

// Validation: a spec maps each allowed field to a check that returns an error text or null ---------

export type Check = (value: unknown) => string | null

export const str = (min: number, max: number): Check => (value) => {
  if (typeof value !== 'string') return 'must be a string'
  if (min > 0 ? value.trim().length < min || value.length > max : value.length > max) {
    return min > 0 ? `must be between ${min} and ${max} characters` : `must be at most ${max} characters`
  }
  return null
}
export const oneOf = (...allowed: string[]): Check => (value) =>
  typeof value === 'string' && allowed.includes(value) ? null : `must be one of ${allowed.join(', ')}`
export const uuid: Check = (value) => (typeof value === 'string' && UUID.test(value) ? null : 'must be a UUID')
export const bool: Check = (value) => (typeof value === 'boolean' ? null : 'must be true or false')
export const date: Check = (value) =>
  typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(Date.parse(`${value}T00:00:00Z`)) ? null : 'must be a date (YYYY-MM-DD)'
export const pattern = (regex: RegExp, hint: string): Check => (value) => (typeof value === 'string' && regex.test(value) ? null : hint)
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

export function validate(body: Row, spec: Record<string, Check>, required: string[] = [], minProperties = 0): Row {
  const errors: FieldError[] = []
  for (const key of Object.keys(body)) {
    if (!Object.hasOwn(spec, key)) errors.push({ pointer: `/${key}`, detail: 'is not allowed' })
  }
  for (const key of required) {
    if (!Object.hasOwn(body, key)) errors.push({ pointer: `/${key}`, detail: 'is required' })
  }
  for (const [key, check] of Object.entries(spec)) {
    const detail = Object.hasOwn(body, key) ? check(body[key]) : null
    if (detail) errors.push({ pointer: `/${key}`, detail })
  }
  if (minProperties > 0 && Object.keys(body).length < minProperties) errors.push({ pointer: '', detail: `must have at least ${minProperties} field` })
  if (errors.length) throw problems.validation(errors)
  return body
}

// ETag and If-Match ------------------------------------------------------------

export const etagOf = (version: number): string => `"${version}"`

function parseIfMatch(header: string): number {
  const match = /^"(\d{1,9})"$/.exec(header.trim())
  if (!match) throw problems.badRequest('If-Match must be a quoted version such as "3".')
  return Number(match[1])
}

export function requireIfMatch(c: Ctx): number {
  const header = c.req.header('If-Match')
  if (header === undefined) throw problems.preconditionRequired()
  return parseIfMatch(header)
}

export function optionalIfMatch(c: Ctx): number | null {
  const header = c.req.header('If-Match')
  return header === undefined ? null : parseIfMatch(header)
}

export function checkVersion(current: number, expected: number, what: string): void {
  if (current !== expected) throw problems.preconditionFailed(`The ${what} changed since you read it (current version ${current}).`)
}

export function notModified(c: Ctx, version: number): boolean {
  const header = c.req.header('If-None-Match')
  if (header === undefined) return false
  return header
    .split(',')
    .map((tag) => tag.trim().replace(/^W\//, ''))
    .some((tag) => tag === '*' || tag === etagOf(version))
}

// Keyset pagination ------------------------------------------------------------

export type Cursor = [string | null, string]

export function parseLimit(raw: string | undefined): number {
  if (raw === undefined) return 25
  const limit = Number(raw)
  if (!Number.isInteger(limit) || limit < 1 || limit > 100) throw problems.badRequest('limit must be an integer from 1 to 100.')
  return limit
}

export function parseSort<T extends string>(raw: string | undefined, allowed: readonly T[], fallback: T): T {
  if (raw === undefined) return fallback
  if (!(allowed as readonly string[]).includes(raw)) throw problems.badRequest(`sort must be one of ${allowed.join(', ')}.`)
  return raw as T
}

export function likePrefix(raw: string): string {
  if (raw.length > 100) throw problems.badRequest('q must have at most 100 characters.')
  return raw.replace(/[\\%_]/g, '\\$&') + '%'
}

function encodeCursor(sort: string, key: Cursor): string {
  return btoa(JSON.stringify({ s: sort, k: key })).replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '')
}

export function decodeCursor(raw: string | undefined, sort: string): Cursor | null {
  if (raw === undefined) return null
  try {
    const parsed = JSON.parse(atob(raw.replaceAll('-', '+').replaceAll('_', '/')))
    const [first, second] = parsed.k
    if (parsed.s === sort && (typeof first === 'string' || first === null) && typeof second === 'string') return [first, second]
  } catch {
    // falls through to the problem below
  }
  throw problems.badRequest('The cursor is not valid.')
}

// "Rows after the cursor" for an ORDER BY (time, id) with the same direction on both columns. It adds its values to params.
export function after(params: unknown[], cursor: Cursor | null, time: string, id: string, dir: 'asc' | 'desc', types: [string, string]): string | null {
  if (!cursor) return null
  const first = params.push(cursor[0])
  const second = params.push(cursor[1])
  return `(${time}, ${id}) ${dir === 'asc' ? '>' : '<'} ($${first}::${types[0]}, $${second}::${types[1]})`
}

export interface PageSpec {
  columns: string
  from: string
  where: string[]
  params: unknown[]
  order: string
  keys: [string, string]
  sort: string
  limit: number
}

export async function runPage(db: Db, spec: PageSpec) {
  const clause = spec.where.length ? `WHERE ${spec.where.join(' AND ')}` : ''
  const rows = await run(
    db,
    `SELECT ${spec.columns}, ${spec.keys[0]} AS _k1, ${spec.keys[1]} AS _k2 FROM ${spec.from} ${clause} ORDER BY ${spec.order} LIMIT ${spec.limit + 1}`,
    spec.params,
  )
  const items = rows.slice(0, spec.limit)
  const last = items[items.length - 1]
  const nextCursor = rows.length > spec.limit && last ? encodeCursor(spec.sort, [last._k1 as string | null, last._k2 as string]) : null
  return {
    items: items.map(({ _k1, _k2, ...item }) => item),
    page: { limit: spec.limit, nextCursor },
  }
}
