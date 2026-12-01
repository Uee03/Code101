import { ChangeDetectionStrategy, Component, input } from '@angular/core';

// TODO 1: add 'warning' to the union (the gallery already uses it, so the build reports an error until you do).
export type BadgeTone = 'info' | 'success' | 'danger';

// The tone adds colour; the words inside the badge carry the meaning. Never use a badge with only a colour.
@Component({
  selector: 'ds-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-tone]': 'tone()' },
  template: '<ng-content />',
  styles: `
    :host {
      --_bg: var(--ds-tone-info-bg);
      --_fg: var(--ds-tone-info-fg);
      display: inline-block;
      padding: var(--ds-space-1) var(--ds-space-3);
      border: 1px solid transparent;
      border-radius: var(--ds-radius-2);
      background: var(--_bg);
      color: var(--_fg);
      font-size: 0.875rem;
      font-weight: 600;
    }

    :host([data-tone='success']) {
      --_bg: var(--ds-tone-success-bg);
      --_fg: var(--ds-tone-success-fg);
    }

    /* TODO 2: add a rule for data-tone='warning' that uses --ds-tone-warning-bg and --ds-tone-warning-fg. */

    :host([data-tone='danger']) {
      --_bg: var(--ds-tone-danger-bg);
      --_fg: var(--ds-tone-danger-fg);
    }
  `
})
export class DsBadge {
  readonly tone = input<BadgeTone>('info');
}
