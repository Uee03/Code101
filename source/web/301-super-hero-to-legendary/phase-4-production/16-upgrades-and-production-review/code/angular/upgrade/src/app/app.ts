import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { BadgeState, KitBadge } from './kit/badge';

@Component({
  selector: 'app-root',
  imports: [KitBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {
  protected readonly current = signal<BadgeState>('info');
}
