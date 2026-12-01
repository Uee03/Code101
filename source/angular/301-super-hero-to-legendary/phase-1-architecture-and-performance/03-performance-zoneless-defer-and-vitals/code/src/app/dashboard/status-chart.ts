import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { STATUSES, Status } from '../data/make-tasks';

@Component({
  selector: 'app-status-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <figure>
      <svg viewBox="0 0 320 160" role="img" [attr.aria-label]="summary()">
        @for (bar of bars(); track bar.status) {
          <rect [attr.x]="bar.x" [attr.y]="bar.y" width="60" [attr.height]="bar.height" fill="currentColor" />
          <text [attr.x]="bar.x + 30" y="152" text-anchor="middle" font-size="10" fill="currentColor">{{ bar.status }}</text>
        }
      </svg>
      <figcaption>{{ summary() }}</figcaption>
    </figure>
  `,
  styles: `
    figure {
      margin: 0;
      min-block-size: 12rem;
    }

    svg {
      inline-size: 100%;
      max-inline-size: 24rem;
    }
  `
})
export class StatusChart {
  readonly counts = input.required<Record<Status, number>>();

  protected readonly bars = computed(() => {
    const counts = this.counts();
    const largest = Math.max(...STATUSES.map((status) => counts[status]), 1);
    return STATUSES.map((status, index) => {
      const height = (counts[status] / largest) * 120;
      return { status, x: index * 80 + 10, y: 130 - height, height };
    });
  });

  // The picture is not readable by a screen reader, so the same numbers are also written as text.
  protected readonly summary = computed(() =>
    STATUSES.map((status) => `${status}: ${this.counts()[status]}`).join(', ')
  );
}
