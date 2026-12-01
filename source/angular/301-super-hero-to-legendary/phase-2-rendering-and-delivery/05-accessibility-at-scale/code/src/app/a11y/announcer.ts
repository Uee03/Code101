import { DOCUMENT, Injectable, inject } from '@angular/core';

export type Politeness = 'polite' | 'assertive';

// One live region per politeness level, created at start-up and kept in the page for the life of the app.
// A region must already exist when its text changes, otherwise some screen readers say nothing.
@Injectable({ providedIn: 'root' })
export class Announcer {
  private readonly document = inject(DOCUMENT);
  private readonly regions: Record<Politeness, HTMLElement> = {
    polite: this.createRegion('polite'),
    assertive: this.createRegion('assertive')
  };

  announce(message: string, politeness: Politeness = 'polite'): void {
    const region = this.regions[politeness];
    // Clearing first makes a repeated message count as a change, so it is read again.
    region.textContent = '';
    setTimeout(() => {
      region.textContent = message;
    }, 50);
  }

  private createRegion(politeness: Politeness): HTMLElement {
    const region = this.document.createElement('div');
    region.setAttribute('aria-live', politeness);
    region.setAttribute('aria-atomic', 'true');
    region.className = 'visually-hidden';
    this.document.body.appendChild(region);
    return region;
  }
}
