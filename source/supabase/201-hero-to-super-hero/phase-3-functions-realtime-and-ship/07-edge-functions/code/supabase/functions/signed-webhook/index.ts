import { withSupabase } from '@supabase/server';

const encoder = new TextEncoder();

function hexToBytes(hex: string): Uint8Array | null {
  if (hex.length % 2 !== 0 || !/^[0-9a-f]*$/i.test(hex)) {
    return null;
  }
  const bytes = new Uint8Array(hex.length / 2);
  for (let i = 0; i < bytes.length; i += 1) {
    bytes[i] = parseInt(hex.slice(i * 2, i * 2 + 2), 16);
  }
  return bytes;
}

async function isValidSignature(secret: string, body: string, signatureHex: string): Promise<boolean> {
  const signature = hexToBytes(signatureHex);
  if (!signature) {
    return false;
  }
  const key = await crypto.subtle.importKey(
    'raw',
    encoder.encode(secret),
    { name: 'HMAC', hash: 'SHA-256' },
    false,
    ['verify'],
  );
  // verify() compares in constant time, so the answer does not leak how many bytes matched.
  return crypto.subtle.verify('HMAC', key, signature, encoder.encode(body));
}

export default {
  // Callers are other servers, not signed-in users, so the caller proves itself with a signature.
  fetch: withSupabase({ auth: 'none' }, async (req) => {
    const secret = Deno.env.get('WEBHOOK_SECRET');
    if (!secret) {
      return Response.json({ error: 'Webhook secret is not configured' }, { status: 500 });
    }

    const body = await req.text();
    const signature = req.headers.get('x-signature') ?? '';
    if (!(await isValidSignature(secret, body, signature))) {
      return Response.json({ error: 'Bad signature' }, { status: 401 });
    }

    return Response.json({ received: true, bytes: body.length });
  }),
};
