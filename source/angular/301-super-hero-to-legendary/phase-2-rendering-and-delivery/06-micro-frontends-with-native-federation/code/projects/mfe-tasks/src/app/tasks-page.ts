import { ChangeDetectionStrategy, Component } from '@angular/core';

// This class is the public contract of the remote: renaming it or its file breaks every shell that loads it.
@Component({
  selector: 'mfe-tasks-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks (from the tasks micro frontend)</h1>
    <ul>
      @for (task of tasks; track task) {
        <li>{{ task }}</li>
      }
    </ul>
  `
})
export class TasksPage {
  protected readonly tasks = ['Write the OpenAPI file', 'Seed the database', 'Build the board'];
}
