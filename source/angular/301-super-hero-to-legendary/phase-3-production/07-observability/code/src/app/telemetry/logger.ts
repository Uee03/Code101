import { Injectable, isDevMode } from '@angular/core';
import { TELEMETRY } from './config';
import { redact, redactFields } from './redact';
import { sendJson } from './transport';

export type LogLevel = 'debug' | 'info' | 'warn' | 'error';

const ORDER: Record<LogLevel, number> = { debug: 0, info: 1, warn: 2, error: 3 };
const MINIMUM_REMOTE_LEVEL: LogLevel = 'warn';

// Structured logging: a short constant message plus flat fields. Never put secrets or whole objects in either.
@Injectable({ providedIn: 'root' })
export class Logger {
  debug(message: string, fields?: Record<string, unknown>): void {
    this.log('debug', message, fields);
  }

  info(message: string, fields?: Record<string, unknown>): void {
    this.log('info', message, fields);
  }

  warn(message: string, fields?: Record<string, unknown>): void {
    this.log('warn', message, fields);
  }

  error(message: string, fields?: Record<string, unknown>): void {
    this.log('error', message, fields);
  }

  private log(level: LogLevel, message: string, fields: Record<string, unknown> = {}): void {
    if (isDevMode()) {
      console[level](message, fields);
    }
    if (ORDER[level] >= ORDER[MINIMUM_REMOTE_LEVEL]) {
      sendJson(TELEMETRY.logsUrl, {
        service: TELEMETRY.service,
        release: TELEMETRY.release,
        level,
        message: redact(message),
        fields: redactFields(fields),
        path: location.pathname,
        time: new Date().toISOString()
      });
    }
  }
}
