import type { Principal } from './auth.ts'
import { type Db, run } from './db.ts'
import { problems } from './problem.ts'

export type Access = 'admin' | 'lead' | 'member'

// The caller's standing in a team, or null when the team does not exist or is not visible to the caller.
export async function teamAccess(db: Db, principal: Principal, teamId: string): Promise<Access | null> {
  if (principal.isAdmin) {
    const found = await run(db, 'SELECT 1 FROM teams WHERE id = $1', [teamId])
    return found.length ? 'admin' : null
  }
  const found = await run(db, 'SELECT role FROM team_members WHERE team_id = $1 AND user_id = $2', [teamId, principal.id])
  return found.length ? (found[0].role as Access) : null
}

// Strangers get 404, so ids cannot be probed; a member who needs more than member rights gets 403.
export function needAccess(access: Access | null, what: string, minimum: 'member' | 'lead' = 'member'): Access {
  if (!access) throw problems.notFound(what)
  if (minimum === 'lead' && access === 'member') throw problems.forbidden('Only a team lead or an admin may do this.')
  return access
}

export function requireAdmin(principal: Principal): void {
  if (!principal.isAdmin) throw problems.forbidden('The admin role is required.')
}
