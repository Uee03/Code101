import { ChangeDetectionStrategy, Component, afterNextRender, signal } from '@angular/core';

@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Welcome</h1>
    <p>This page is the same for everyone, so it is prerendered once at build time.</p>
    <p>
      @if (time()) {
        Your local time: {{ time() }}
      } @else {
        Your local time appears after the page starts in the browser.
      }
    </p>
  `
})
export class Home {
  protected readonly time = signal('');

  constructor() {
    // afterNextRender runs only in the browser: the server and the first browser render both show the @else text.
    afterNextRender(() => this.time.set(new Date().toLocaleTimeString()));
  }
}
