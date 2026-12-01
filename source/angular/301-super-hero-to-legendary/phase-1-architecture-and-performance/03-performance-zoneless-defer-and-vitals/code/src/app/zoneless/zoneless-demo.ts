import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-zoneless-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Zoneless check</h1>
    <p>Plain field: {{ plain }}</p>
    <p>Signal: {{ counter() }}</p>
    <button type="button" (click)="plainLater()">Add 1 to the plain field after half a second</button>
    <button type="button" (click)="increment()">Add 1 to the signal</button>
  `
})
export class ZonelessDemo {
  protected plain = 0;
  protected readonly counter = signal(0);

  // A timer callback tells Angular nothing: without Zone.js nobody asks the view to refresh.
  protected plainLater(): void {
    setTimeout(() => {
      this.plain += 1;
    }, 500);
  }

  protected increment(): void {
    this.counter.update((value) => value + 1);
  }
}
