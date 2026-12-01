import { onCLS, onINP, onLCP, type Metric } from 'web-vitals';
import { report, truncate } from './report';

export function reportError(source: string, error: unknown, componentStack?: string): void {
  const problem = error instanceof Error ? error : new Error(String(error));
  report({
    type: 'error',
    name: `${source}:${problem.name}`,
    message: truncate(problem.message),
    stack: truncate(problem.stack ?? ''),
    componentStack: componentStack ? truncate(componentStack) : undefined,
  });
}

export function installGlobalHandlers(): void {
  window.addEventListener('error', (event) => {
    reportError('window.error', event.error ?? event.message);
  });
  window.addEventListener('unhandledrejection', (event) => {
    reportError('unhandledrejection', event.reason);
  });
}

function reportVital(metric: Metric): void {
  report({
    type: 'web-vital',
    name: metric.name,
    value: Math.round(metric.value * 1000) / 1000,
    rating: metric.rating,
  });
}

export function installWebVitals(): void {
  onCLS(reportVital);
  onINP(reportVital);
  onLCP(reportVital);
}
