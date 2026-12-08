import { TELEMETRY } from './config';
import { sendJson } from './transport';

export interface FinishedSpan {
  readonly traceId: string;
  readonly spanId: string;
  readonly name: string;
  readonly startMs: number;
  readonly endMs: number;
  readonly attributes: Record<string, string | number>;
  readonly error: boolean;
}

// Decided once per page load, so a trace is either complete or absent.
export const tracingEnabled = Math.random() < TELEMETRY.traceSampleRate;

function randomHex(bytes: number): string {
  const data = crypto.getRandomValues(new Uint8Array(bytes));
  return Array.from(data, (byte) => byte.toString(16).padStart(2, '0')).join('');
}

export const newTraceId = (): string => randomHex(16);
export const newSpanId = (): string => randomHex(8);

// W3C Trace Context: version-traceid-parentid-flags. Flags 01 means "sampled".
export const traceparent = (traceId: string, spanId: string): string => `00-${traceId}-${spanId}-01`;

const pending: FinishedSpan[] = [];

export function recordSpan(span: FinishedSpan): void {
  pending.push(span);
  if (pending.length >= 10) {
    flushSpans();
  }
}

export function flushSpans(): void {
  if (pending.length === 0) {
    return;
  }
  sendJson(TELEMETRY.tracesUrl, toOtlpJson(pending.splice(0, pending.length)));
}

export function startTracing(): void {
  setInterval(flushSpans, 5000);
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') {
      flushSpans();
    }
  });
}

type AnyValue = { stringValue: string } | { intValue: string };

function attribute(key: string, value: string | number): { key: string; value: AnyValue } {
  return { key, value: typeof value === 'number' ? { intValue: String(value) } : { stringValue: value } };
}

const toUnixNano = (ms: number): string => (BigInt(Math.round(ms)) * 1_000_000n).toString();

// The OTLP/HTTP JSON shape: resource, scope, spans. Ids are hex strings, times are nanoseconds as decimal strings,
// kind 3 is CLIENT; status code 0 is unset (instrumentation leaves a successful call unset) and 2 is ERROR.
function toOtlpJson(spans: FinishedSpan[]): unknown {
  return {
    resourceSpans: [
      {
        resource: {
          attributes: [attribute('service.name', TELEMETRY.service), attribute('service.version', TELEMETRY.release)]
        },
        scopeSpans: [
          {
            scope: { name: 'tasks-web.http' },
            spans: spans.map((span) => ({
              traceId: span.traceId,
              spanId: span.spanId,
              name: span.name,
              kind: 3,
              startTimeUnixNano: toUnixNano(span.startMs),
              endTimeUnixNano: toUnixNano(span.endMs),
              attributes: Object.entries(span.attributes).map(([key, value]) => attribute(key, value)),
              status: { code: span.error ? 2 : 0 }
            }))
          }
        ]
      }
    ]
  };
}
