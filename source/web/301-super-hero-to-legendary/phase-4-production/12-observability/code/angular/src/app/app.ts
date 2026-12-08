import { HttpErrorResponse, HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Logger } from './telemetry/logger';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {
  private readonly http = inject(HttpClient);
  private readonly logger = inject(Logger);
  protected readonly result = signal('Nothing requested yet.');

  protected load(path: string): void {
    this.http.get<unknown>(path).subscribe({
      next: (body) => {
        this.result.set(`OK: ${JSON.stringify(body)}`);
        this.logger.info('request ok', { path });
      },
      error: (error: HttpErrorResponse) => {
        this.result.set(`Failed with status ${error.status}`);
        this.logger.error('request failed', { path, status: error.status });
      }
    });
  }

  protected crash(): void {
    throw new Error('Demo failure in a click handler for user bob@example.com');
  }
}
