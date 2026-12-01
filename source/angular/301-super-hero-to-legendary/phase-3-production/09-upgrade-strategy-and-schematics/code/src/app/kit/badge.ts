import { ChangeDetectionStrategy, Component, computed, effect, input } from '@angular/core';
import { deprecate } from './deprecate';

export type BadgeState = 'info' | 'success' | 'danger';

// Version 2.0.0 of the kit renamed the "status" input to "state". The old name still works for one major version.
@Component({
  selector: 'kit-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<span class="badge" [attr.data-state]="effective()"><ng-content /></span>',
  styles: `
    .badge {
      display: inline-block;
      padding: 0.125rem 0.75rem;
      border: 2px solid CanvasText;
      border-radius: 0.5rem;
      font-weight: 600;
    }

    .badge[data-state='danger'] {
      border-style: dashed;
    }

    .badge[data-state='success'] {
      border-style: double;
    }
  `
})
export class KitBadge {
  readonly state = input<BadgeState>();

  /** @deprecated Use `state`. Removed in 3.0.0. */
  readonly status = input<BadgeState>();

  protected readonly effective = computed(() => this.state() ?? this.status() ?? 'info');

  constructor() {
    effect(() => {
      if (this.status() !== undefined) {
        deprecate('kit-badge [status]', 'use [state] instead; "status" is removed in 3.0.0.');
      }
    });
  }
}
