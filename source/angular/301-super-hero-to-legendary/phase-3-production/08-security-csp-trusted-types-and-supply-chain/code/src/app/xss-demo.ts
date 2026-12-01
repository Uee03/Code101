import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';

@Component({
  selector: 'app-xss-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="xss-heading">
      <h2 id="xss-heading">Untrusted text</h2>
      <label for="payload">Text from "the user"</label>
      <input id="payload" #box [value]="payload()" (input)="payload.set(box.value)" size="60" />

      <h3>Interpolation (escaped)</h3>
      <p>{{ payload() }}</p>

      <h3>innerHTML (sanitized by Angular)</h3>
      <p [innerHTML]="payload()"></p>

      <h3>bypassSecurityTrustHtml (dangerous)</h3>
      <button type="button" (click)="trustIt.set(true)">Trust it</button>
      @if (trusted(); as html) {
        <p [innerHTML]="html"></p>
      }
    </section>
  `
})
export class XssDemo {
  private readonly sanitizer = inject(DomSanitizer);

  protected readonly payload = signal(`<img src="x" onerror="document.title='pwned'"><b>bold</b>`);
  protected readonly trustIt = signal(false);

  // Marking user text as trusted HTML is the one line that turns Angular's protection off. This lesson shows the browser stopping it.
  protected readonly trusted = computed(() => (this.trustIt() ? this.sanitizer.bypassSecurityTrustHtml(this.payload()) : null));
}
