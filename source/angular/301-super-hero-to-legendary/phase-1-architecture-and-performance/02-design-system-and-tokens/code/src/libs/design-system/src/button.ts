import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger';

// A component with an attribute selector styles a native <button>: keyboard, focus and form behaviour stay the browser's.
@Component({
  selector: 'button[dsButton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-variant]': 'variant()' },
  template: '<ng-content />',
  styles: `
    :host {
      --_bg: var(--ds-color-accent);
      --_fg: var(--ds-color-on-accent);
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-block-size: var(--ds-size-target);
      min-inline-size: var(--ds-size-target);
      padding-inline: var(--ds-space-4);
      border: 2px solid var(--_bg);
      border-radius: var(--ds-radius-2);
      background: var(--_bg);
      color: var(--_fg);
      font: inherit;
      cursor: pointer;
      transition: filter var(--ds-motion-fast);
    }

    :host([data-variant='secondary']) {
      --_bg: transparent;
      --_fg: var(--ds-color-text);
      border-color: var(--ds-color-border);
    }

    :host([data-variant='danger']) {
      --_bg: var(--ds-tone-danger-bg);
      --_fg: var(--ds-tone-danger-fg);
    }

    :host(:hover:not(:disabled)) {
      filter: brightness(1.1);
    }

    :host(:focus-visible) {
      outline: var(--ds-focus-width) solid var(--ds-color-focus);
      outline-offset: 2px;
    }

    :host(:disabled) {
      opacity: 0.6;
      cursor: not-allowed;
    }
  `
})
export class DsButton {
  readonly variant = input<ButtonVariant>('primary');
}
