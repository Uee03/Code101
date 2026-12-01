import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { tap } from 'rxjs';
import { TELEMETRY } from './config';
import { newSpanId, newTraceId, recordSpan, traceparent, tracingEnabled } from './trace';

// One client span per same-origin API call, and a traceparent header so the server can join the same trace.
// Cross-origin and third-party URLs are left alone: they must not learn your trace ids.
export const traceInterceptor: HttpInterceptorFn = (request, next) => {
  if (!tracingEnabled || !request.url.startsWith(TELEMETRY.tracedPathPrefix)) {
    return next(request);
  }

  const traceId = newTraceId();
  const spanId = newSpanId();
  const startMs = Date.now();
  const path = request.url.split('?')[0];

  const finish = (error: boolean, status: number): void => {
    recordSpan({
      traceId,
      spanId,
      name: `${request.method} ${path}`,
      startMs,
      endMs: Date.now(),
      attributes: { 'http.request.method': request.method, 'url.path': path, 'http.response.status_code': status },
      error
    });
  };

  return next(request.clone({ setHeaders: { traceparent: traceparent(traceId, spanId) } })).pipe(
    tap({
      next: (event) => {
        if (event instanceof HttpResponse) {
          finish(false, event.status);
        }
      },
      error: (error: unknown) => finish(true, error instanceof HttpErrorResponse ? error.status : 0)
    })
  );
};
