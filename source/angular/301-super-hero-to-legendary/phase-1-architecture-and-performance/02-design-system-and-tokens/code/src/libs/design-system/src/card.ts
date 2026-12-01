import { ChangeDetectionStrategy, Component, input } from '@angular/core';

// The heading level is part of the API: a component cannot know where it sits in the page outline, the caller can.
@Component({
  selector: 'ds-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      @switch (level()) {
        @case (3) {
          <h3>{{ heading() }}</h3>
        }
        @case (4) {
          <h4>{{ heading() }}</h4>
        }
        @default {
          <h2>{{ heading() }}</h2>
        }
      }
      <ng-content />
    </section>
  `,
  styles: `
    section {
      margin-block: var(--ds-space-4);
      padding: var(--ds-space-4);
      border: 1px solid var(--ds-color-border);
      border-radius: var(--ds-radius-2);
      background: var(--ds-color-surface);
    }

    h2,
    h3,
    h4 {
      margin-block-start: 0;
    }
  `
})
export class DsCard {
  readonly heading = input.required<string>();
  readonly level = input<2 | 3 | 4>(2);
}
