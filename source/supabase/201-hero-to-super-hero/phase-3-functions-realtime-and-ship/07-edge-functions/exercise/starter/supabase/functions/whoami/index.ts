import { withSupabase } from '@supabase/server';

export default {
  fetch: withSupabase({ auth: 'user' }, async (_req, ctx) => {
    // TODO: answer with JSON that holds the caller's id, email and role, read from ctx.userClaims.
    // Use Response.json({ id: ..., email: ..., role: ... }); use ?? null when a value may be missing.
    return Response.json({});
  }),
};
