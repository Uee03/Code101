import { createLocalJWKSet, createRemoteJWKSet, jwtVerify, type JWTPayload, type JWTVerifyGetKey } from 'jose'
import { config } from './config.ts'
import { ApiError, problems } from './problem.ts'

export interface Principal {
  id: string
  roles: string[]
  scopes: string[]
  isAdmin: boolean
  username: string | null
  email: string | null
  displayName: string | null
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
let keys: JWTVerifyGetKey | undefined

function keySet(): JWTVerifyGetKey {
  if (!keys) {
    keys = config.localJwks ? createLocalJWKSet(JSON.parse(config.localJwks)) : createRemoteJWKSet(new URL(config.jwksUrl))
  }
  return keys
}

function strings(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : []
}

function text(value: unknown): string | null {
  return typeof value === 'string' && value.trim() ? value.trim() : null
}

// One normalised caller, whichever identity provider signed the token.
function principalFrom(payload: JWTPayload): Principal {
  const id = String(payload.sub ?? '')
  if (!UUID.test(id)) throw problems.unauthorized('The token subject is not a user id.')
  const oidc = config.authMode === 'oidc'
  const claimed = oidc ? strings((payload.realm_access as { roles?: unknown } | undefined)?.roles) : strings(payload.roles)
  const roles = ['admin', 'member'].filter((role) => claimed.includes(role))
  const metadata = (payload.user_metadata ?? {}) as Record<string, unknown>
  return {
    id,
    roles: roles.length ? roles : ['member'],
    scopes: typeof payload.scope === 'string' ? payload.scope.split(' ').filter((scope) => scope.startsWith('tasks:')) : [],
    isAdmin: roles.includes('admin'),
    username: text(oidc ? payload.preferred_username : metadata.username),
    email: text(payload.email),
    displayName: text(oidc ? payload.name : metadata.full_name),
  }
}

export async function verifyBearer(header: string): Promise<Principal> {
  const match = /^Bearer\s+(\S+)$/i.exec(header)
  if (!match) throw problems.unauthorized('The Authorization header must be a Bearer token.')
  try {
    const { payload } = await jwtVerify(match[1], keySet(), {
      issuer: config.issuer,
      audience: config.audience,
      algorithms: config.algorithms,
      clockTolerance: 30,
      requiredClaims: ['exp', 'sub'],
    })
    return principalFrom(payload)
  } catch (error) {
    if (error instanceof ApiError) throw error
    throw problems.unauthorized('The access token is invalid or expired.')
  }
}
