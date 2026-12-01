import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>This page exists to show that focus moves to the heading after a navigation.</p>
    <button type="button" (click)="subscribe()" [disabled]="subscribed()">Subscribe to updates</button>
  `
})
export class About {
  protected readonly subscribed = signal(false);

  // TODO 1: inject the Announcer from '../a11y/announcer'.
  // TODO 2: after the signal is set, announce "Subscribed to updates." (polite).
  // TODO 3: a button that becomes `disabled` while it has focus can lose keyboard focus (browsers differ), and the user loses their place.
  //         Replace [disabled] by [attr.aria-disabled]="subscribed()" and make subscribe() do nothing when already subscribed.
  protected subscribe(): void {
    this.subscribed.set(true);
  }
}
