// Telemetry must never break the application: every failure here is swallowed.
export function sendJson(url: string, payload: unknown): void {
  try {
    const body = JSON.stringify(payload);
    if (!navigator.sendBeacon(url, new Blob([body], { type: 'application/json' }))) {
      void fetch(url, {
        method: 'POST',
        body,
        keepalive: true,
        headers: { 'Content-Type': 'application/json' }
      }).catch(() => undefined);
    }
  } catch {
    // Nothing to do: losing one report is better than throwing from inside the error handler.
  }
}
