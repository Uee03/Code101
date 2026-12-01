import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'shared-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      <h2>{{ heading() }}</h2>
      <ng-content />
    </section>
  `,
  styles: `
    section {
      border: 1px solid CanvasText;
      border-radius: 0.5rem;
      padding: 1rem;
      margin-block: 1rem;
    }

    h2 {
      margin-top: 0;
      font-size: 1.25rem;
    }
  `
})
export class Panel {
  readonly heading = input.required<string>();
}
