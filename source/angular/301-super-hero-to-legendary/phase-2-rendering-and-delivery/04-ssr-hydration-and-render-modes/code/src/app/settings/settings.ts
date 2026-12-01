import { ChangeDetectionStrategy, Component, afterNextRender, signal } from '@angular/core';

const STORAGE_KEY = 'compact-list';

@Component({
  selector: 'app-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Settings</h1>
    <label>
      <input type="checkbox" [checked]="compact()" (change)="toggle()" />
      Compact lists
    </label>
  `
})
export class Settings {
  protected readonly compact = signal(false);

  constructor() {
    afterNextRender(() => this.compact.set(localStorage.getItem(STORAGE_KEY) === 'yes'));
  }

  protected toggle(): void {
    this.compact.update((value) => !value);
    localStorage.setItem(STORAGE_KEY, this.compact() ? 'yes' : 'no');
  }
}
