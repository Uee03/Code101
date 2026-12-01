import { ChangeDetectionStrategy, Component } from '@angular/core';
import { DsBadge, DsButton, DsCard, DsThemeSwitcher } from '@acme/ds';

@Component({
  selector: 'app-root',
  imports: [DsBadge, DsButton, DsCard, DsThemeSwitcher],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {}
