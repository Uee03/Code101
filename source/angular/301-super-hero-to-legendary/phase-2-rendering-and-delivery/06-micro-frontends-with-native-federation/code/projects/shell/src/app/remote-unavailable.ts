import { ChangeDetectionStrategy, Component } from '@angular/core';

// Shown when the remote cannot be loaded: it is down, its address changed, or the network failed.
@Component({
  selector: 'app-remote-unavailable',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks are not available right now</h1>
    <p>The tasks module could not be loaded. The rest of the application still works. Please try again in a moment.</p>
  `
})
export class RemoteUnavailable {}
