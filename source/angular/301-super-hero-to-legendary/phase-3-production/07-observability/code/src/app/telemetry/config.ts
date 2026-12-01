export const TELEMETRY = {
  service: 'tasks-web',
  release: '1.0.0',
  errorsUrl: '/telemetry/errors',
  logsUrl: '/telemetry/logs',
  tracesUrl: '/telemetry/v1/traces',
  // Only same-origin API calls under this prefix get a trace header and a span.
  tracedPathPrefix: '/api/',
  maxErrorsPerMinute: 5,
  dedupeWindowMs: 60_000,
  // 1 traces every page load. The decision is made once per page load.
  traceSampleRate: 1
} as const;
