import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TasksPage } from './tasks-page';

// Only used when this application runs on its own (npm run start:tasks); the shell loads TasksPage directly.
@Component({
  selector: 'app-root',
  imports: [TasksPage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <mfe-tasks-page />
    </main>
  `
})
export class App {}
