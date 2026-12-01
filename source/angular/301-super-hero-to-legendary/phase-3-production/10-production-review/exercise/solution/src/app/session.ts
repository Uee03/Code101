import { Injectable, computed, signal } from '@angular/core';

// The demo token lives only in memory (lesson 08). Nothing is written to any browser storage.
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly token = signal<string | null>(null);
  readonly signedIn = computed(() => this.token() !== null);

  signIn(): void {
    this.token.set('demo-token-not-a-secret');
  }

  signOut(): void {
    this.token.set(null);
  }
}
