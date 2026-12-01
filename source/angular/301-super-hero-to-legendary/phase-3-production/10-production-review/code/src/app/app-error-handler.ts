import { ErrorHandler, Injectable } from '@angular/core';

// A stub: log the kind of error without its message or stack, which can contain personal data.
// In a real release, replace it with the redacting, rate-limited reporter of lesson 07.
@Injectable()
export class AppErrorHandler implements ErrorHandler {
  handleError(error: unknown): void {
    console.error('Unhandled error:', error instanceof Error ? error.name : typeof error);
  }
}
