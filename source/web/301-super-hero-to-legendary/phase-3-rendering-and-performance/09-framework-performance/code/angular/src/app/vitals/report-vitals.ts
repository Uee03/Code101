import type { Metric } from 'web-vitals';

const ENDPOINT = '/telemetry/vitals';

// 1 reports every page load. Lower it (for example to 0.1) when volume or cost matters; the dice are rolled once per page load.
export const SAMPLE_RATE = 1;

function send(metric: Metric): void {
  const body = JSON.stringify({
    name: metric.name,
    value: metric.value,
    rating: metric.rating,
    id: metric.id,
    navigationType: metric.navigationType,
    path: location.pathname
  });
  // sendBeacon survives the page being closed; fetch with keepalive is the fallback when the browser refuses the beacon.
  if (!navigator.sendBeacon(ENDPOINT, new Blob([body], { type: 'application/json' }))) {
    void fetch(ENDPOINT, { method: 'POST', body, keepalive: true, headers: { 'Content-Type': 'application/json' } });
  }
}

export async function reportWebVitals(): Promise<void> {
  if (Math.random() >= SAMPLE_RATE) {
    return;
  }
  const { onCLS, onINP, onLCP } = await import('web-vitals');
  onCLS(send);
  onINP(send);
  onLCP(send);
}
