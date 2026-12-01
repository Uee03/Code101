import { withSupabase } from '@supabase/server';

export default {
  fetch: withSupabase({ auth: 'user' }, async (_req, ctx) => {
    return Response.json({
      id: ctx.userClaims?.id ?? null,
      email: ctx.userClaims?.email ?? null,
      role: ctx.userClaims?.role ?? null,
    });
  }),
};
