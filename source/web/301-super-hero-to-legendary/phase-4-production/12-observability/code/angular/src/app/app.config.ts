import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, ErrorHandler, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { GlobalErrorHandler } from './telemetry/error-handler';
import { startTracing } from './telemetry/trace';
import { traceInterceptor } from './telemetry/trace.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: ErrorHandler, useClass: GlobalErrorHandler },
    provideHttpClient(withInterceptors([traceInterceptor])),
    provideAppInitializer(startTracing)
  ]
};
