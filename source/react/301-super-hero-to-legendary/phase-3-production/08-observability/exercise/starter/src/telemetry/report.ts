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

const sessionSampled = Math.random() < telemetry.sampleRate;

export function truncate(value: string, max = 500): string {
  return value.length > max ? `${value.slice(0, max)}...` : value;
}

export function report(event: TelemetryEvent): void {
  if (event.type !== 'error' && !sessionSampled) return;

  // TODO 1: add a redactUrl(raw) function that keeps origin + pathname and drops query and hash,
  // and use it for `page` below.
  // TODO 2: allow at most 20 events per minute and send the same error message only once per minute.
  const body = JSON.stringify({
    ...event,
    appVersion: telemetry.appVersion,
    page: window.location.href,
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
