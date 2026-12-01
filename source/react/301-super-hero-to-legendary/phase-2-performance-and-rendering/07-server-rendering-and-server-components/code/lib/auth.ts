import 'server-only';

// Teaching stub. A real app reads the session cookie or token here and throws when there is none.
export async function requireUser(): Promise<{ id: string }> {
  return { id: 'demo-user' };
}
