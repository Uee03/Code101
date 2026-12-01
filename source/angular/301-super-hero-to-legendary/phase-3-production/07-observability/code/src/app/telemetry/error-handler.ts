import { ErrorHandler, Injectable } from '@angular/core';
import { TELEMETRY } from './config';
import { redact } from './redact';
import { sendJson } from './transport';

interface NormalisedError {
  readonly name: string;
  readonly message: string;
  readonly stack: string;
}

function normalise(error: unknown): NormalisedError {
  if (error instanceof Error) {
    return { name: error.name, message: error.message, stack: error.stack ?? '' };
  }
  return { name: 'NonError', message: String(error), stack: '' };
}

// A small stable hash (djb2): the same error from the same place gets the same fingerprint, so a server can group them.
function fingerprintOf(text: string): string {
  let value = 5381;
  for (let index = 0; index < text.length; index += 1) {
    value = ((value << 5) + value + text.charCodeAt(index)) | 0;
  }
  return (value >>> 0).toString(16);
}

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly lastSent = new Map<string, number>();
  private windowStart = 0;
  private sentInWindow = 0;

  handleError(error: unknown): void {
    // Keep Angular's default behaviour: the error stays visible in the developer console.
    console.error(error);
    try {
      this.report(error);
    } catch {
      // The error handler must never throw.
    }
  }

  private report(error: unknown): void {
    const { name, message, stack } = normalise(error);
    const safeMessage = redact(message);
    const firstFrame = stack.split('\n')[1]?.trim() ?? '';
    const fingerprint = fingerprintOf(`${name}|${safeMessage}|${firstFrame}`);
    const now = Date.now();

    const last = this.lastSent.get(fingerprint);
    if (last !== undefined && now - last < TELEMETRY.dedupeWindowMs) {
      return;
    }
    this.lastSent.set(fingerprint, now);

    if (now - this.windowStart > 60_000) {
      this.windowStart = now;
      this.sentInWindow = 0;
    }
    if (this.sentInWindow >= TELEMETRY.maxErrorsPerMinute) {
      return;
    }
    this.sentInWindow += 1;

    sendJson(TELEMETRY.errorsUrl, {
      service: TELEMETRY.service,
      release: TELEMETRY.release,
      name,
      message: safeMessage,
      stack: redact(stack),
      fingerprint,
      path: location.pathname,
      time: new Date(now).toISOString()
    });
  }
}
