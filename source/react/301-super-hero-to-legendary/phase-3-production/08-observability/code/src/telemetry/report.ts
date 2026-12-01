export const telemetry = {
  endpoint: '/telemetry',
  appVersion: '1.0.0',
  sampleRate: 1,
};

export type TelemetryEvent = {
  type: 'error' | 'web-vital' | 'request';
  name: string;
  message?: string;
  stack?: string;
  componentStack?: string;
  value?: number;
  rating?: string;
  status?: number;
  durationMs?: number;
  traceId?: string;
};

const maxPerMinute = 20;
const sessionSampled = Math.random() < telemetry.sampleRate;
const seenErrors = new Set<string>();
let windowStart = Date.now();
let sentInWindow = 0;

// Keep the address but drop the query string and the hash: they can carry tokens and personal data.
export function redactUrl(raw: string): string {
  try {
    const url = new URL(raw, window.location.origin);
    return `${url.origin}${url.pathname}`;
  } catch {
    return 'invalid-url';
  }
}

export function truncate(value: string, max = 500): string {
  return value.length > max ? `${value.slice(0, max)}...` : value;
}

export function report(event: TelemetryEvent): void {
  if (event.type !== 'error' && !sessionSampled) return;

  const now = Date.now();
  if (now - windowStart > 60_000) {
    windowStart = now;
    sentInWindow = 0;
    seenErrors.clear();
  }
  if (event.type === 'error') {
    const key = event.message ?? event.name;
    if (seenErrors.has(key)) return;
    seenErrors.add(key);
  }
  if (sentInWindow >= maxPerMinute) return;
  sentInWindow += 1;

  const body = JSON.stringify({
    ...event,
    appVersion: telemetry.appVersion,
    page: redactUrl(window.location.href),
    at: new Date().toISOString(),
  });
  const queued = navigator.sendBeacon(
    telemetry.endpoint,
    new Blob([body], { type: 'application/json' }),
  );
  if (!queued) {
    void fetch(telemetry.endpoint, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body,
      keepalive: true,
    }).catch(() => undefined);
  }
}
