import { Injectable, computed, signal } from '@angular/core';

interface Session {
  readonly token: string;
  readonly expiresAt: number;
}

// The token lives only in this object's memory: not in localStorage, sessionStorage, a cookie readable by scripts, or the URL.
// A reload forgets it; the sign-in flow (Angular 201 lesson 06) gets a new one without asking the user again.
@Injectable({ providedIn: 'root' })
export class TokenStore {
  private readonly session = signal<Session | null>(null);
  readonly signedIn = computed(() => this.session() !== null);

  set(token: string, expiresInSeconds: number): void {
    this.session.set({ token, expiresAt: Date.now() + expiresInSeconds * 1000 });
  }

  get(): string | null {
    const current = this.session();
    if (!current || Date.now() >= current.expiresAt) {
      return null;
    }
    return current.token;
  }

  clear(): void {
    this.session.set(null);
  }
}
