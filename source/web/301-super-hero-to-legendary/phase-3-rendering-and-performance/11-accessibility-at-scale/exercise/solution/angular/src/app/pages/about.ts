import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Announcer } from '../a11y/announcer';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>This page exists to show that focus moves to the heading after a navigation.</p>
    <button type="button" (click)="subscribe()" [attr.aria-disabled]="subscribed()">Subscribe to updates</button>
  `
})
export class About {
  private readonly announcer = inject(Announcer);
  protected readonly subscribed = signal(false);

  // aria-disabled keeps the button focusable: a button that becomes disabled while it has focus can lose that focus.
  protected subscribe(): void {
    if (this.subscribed()) {
      return;
    }
    this.subscribed.set(true);
    this.announcer.announce('Subscribed to updates.');
  }
}
