import { Injectable, computed, inject, signal } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly sanitizer = inject(DomSanitizer);
  private readonly token = signal<string | null>(localStorage.getItem('access_token'));
  readonly signedIn = computed(() => this.token() !== null);

  // TODO 1: run "npm run gate" and read the two FAIL lines.
  // TODO 2: keep the token in memory only: remove the localStorage calls (here and in signOut).
  signIn(): void {
    const value = 'demo-token-not-a-secret';
    localStorage.setItem('access_token', value);
    this.token.set(value);
  }

  signOut(): void {
    localStorage.removeItem('access_token');
    this.token.set(null);
  }

  // TODO 3: delete this method and the DomSanitizer import. Nothing calls it, and trusting HTML is a security decision.
  greeting(name: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(`<b>${name}</b>`);
  }
}
