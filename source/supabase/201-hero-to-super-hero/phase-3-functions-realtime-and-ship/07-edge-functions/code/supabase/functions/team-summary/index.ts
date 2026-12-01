import { withSupabase } from '@supabase/server';

export default {
  fetch: withSupabase({ auth: 'user' }, async (req, ctx) => {
    if (req.method !== 'POST') {
      return Response.json({ error: 'Use POST' }, { status: 405 });
    }

    const body = await req.json().catch(() => null);
    const teamId = typeof body?.team_id === 'string' ? body.team_id : null;
    if (!teamId) {
      return Response.json({ error: 'team_id is required' }, { status: 400 });
    }

    // ctx.supabase runs as the signed-in caller, so the policies of lesson 04 apply.
    const { data, error } = await ctx.supabase.from('tasks').select('status').eq('team_id', teamId);
    if (error) {
      return Response.json({ error: error.message }, { status: 400 });
    }

    const counts: Record<string, number> = { todo: 0, doing: 0, done: 0 };
    for (const row of data ?? []) {
      counts[row.status] += 1;
    }

    return Response.json({ team_id: teamId, counts, caller: ctx.userClaims?.id ?? null });
  }),
};
