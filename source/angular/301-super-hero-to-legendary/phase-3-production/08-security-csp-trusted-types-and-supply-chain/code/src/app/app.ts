import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TokenDemo } from './token-demo';
import { XssDemo } from './xss-demo';

@Component({
  selector: 'app-root',
  imports: [XssDemo, TokenDemo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <h1>Security lab</h1>
      <app-xss-demo />
      <app-token-demo />
    </main>
  `
})
export class App {}
