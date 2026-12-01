import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Theme, ThemeService } from './theme.service';

@Component({
  selector: 'ds-theme-switcher',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fieldset>
      <legend>Theme</legend>
      @for (option of options; track option.value) {
        <label>
          <input
            type="radio"
            name="ds-theme"
            [value]="option.value"
            [checked]="themes.theme() === option.value"
            (change)="themes.theme.set(option.value)"
          />
          {{ option.label }}
        </label>
      }
    </fieldset>
  `,
  styles: `
    fieldset {
      display: inline-flex;
      gap: var(--ds-space-4);
      border: 1px solid var(--ds-color-border);
      border-radius: var(--ds-radius-2);
    }

    label {
      display: inline-flex;
      align-items: center;
      gap: var(--ds-space-2);
      min-block-size: var(--ds-size-target);
    }
  `
})
export class DsThemeSwitcher {
  protected readonly themes = inject(ThemeService);
  protected readonly options: readonly { value: Theme; label: string }[] = [
    { value: 'system', label: 'System' },
    { value: 'light', label: 'Light' },
    { value: 'dark', label: 'Dark' }
  ];
}
