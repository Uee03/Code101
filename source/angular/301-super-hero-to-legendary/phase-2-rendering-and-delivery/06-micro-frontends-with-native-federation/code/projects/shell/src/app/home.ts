import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Shell</h1>
    <p>This page belongs to the shell. The Tasks page is loaded at run time from another application.</p>
  `
})
export class Home {}
