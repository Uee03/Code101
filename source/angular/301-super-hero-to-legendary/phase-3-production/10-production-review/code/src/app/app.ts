import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { SessionStore } from './session';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <h1>Release gate demo</h1>
      <p aria-live="polite">Signed in: {{ session.signedIn() ? 'yes' : 'no' }}</p>
      <button type="button" (click)="session.signIn()">Sign in</button>
      <button type="button" (click)="session.signOut()">Sign out</button>
    </main>
  `
})
export class App {
  protected readonly session = inject(SessionStore);
}
