import { report } from './report';

function randomHex(bytes: number): string {
  const values = new Uint8Array(bytes);
  crypto.getRandomValues(values);
  return Array.from(values, (value) => value.toString(16).padStart(2, '0')).join('');
}

// W3C Trace Context: version "00", 16-byte trace id, 8-byte span id, flags "01" (sampled).
export function newTraceparent(): { traceId: string; header: string } {
  const traceId = randomHex(16);
  return { traceId, header: `00-${traceId}-${randomHex(8)}-01` };
}

// Only paths on our own origin: a trace header must not be sent to third parties.
export async function tracedFetch(path: string, init: RequestInit = {}): Promise<Response> {
  if (!path.startsWith('/')) throw new Error('tracedFetch only accepts same-origin paths');

  const { traceId, header } = newTraceparent();
  const headers = new Headers(init.headers);
  headers.set('traceparent', header);
  const name = `${init.method ?? 'GET'} ${path}`;
  const started = performance.now();

  try {
    const response = await fetch(path, { ...init, headers });
    report({
      type: 'request',
      name,
      status: response.status,
      durationMs: Math.round(performance.now() - started),
      traceId,
    });
    return response;
  } catch (error) {
    report({
      type: 'request',
      name,
      status: 0,
      durationMs: Math.round(performance.now() - started),
      traceId,
    });
    throw error;
  }
}
