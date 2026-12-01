import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { isApiRequest } from './security/bearer.interceptor';
import { TokenStore } from './security/token-store';

@Component({
  selector: 'app-token-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="token-heading">
      <h2 id="token-heading">Where the bearer token may go</h2>
      <p>Signed in: {{ store.signedIn() ? 'yes' : 'no' }}</p>
      <button type="button" (click)="store.set('demo-token-not-a-secret', 300)">Sign in (demo token)</button>
      <button type="button" (click)="store.clear()">Sign out</button>
      <ul>
        @for (url of urls; track url) {
          <li>{{ url }}: {{ attached(url) ? 'token attached' : 'no token' }}</li>
        }
      </ul>
    </section>
  `
})
export class TokenDemo {
  protected readonly store = inject(TokenStore);
  protected readonly urls = [
    'http://localhost:8000/v1/tasks',
    'https://evil.example/steal',
    '/assets/logo.svg',
    'http://localhost.evil.example:8000/v1/tasks'
  ];

  protected attached(url: string): boolean {
    return this.store.signedIn() && isApiRequest(url);
  }
}
