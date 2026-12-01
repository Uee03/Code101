import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Task } from './task';

@Component({
  selector: 'app-tasks-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks</h1>
    <ul>
      @for (task of tasks(); track task.id) {
        <li><a [routerLink]="['/tasks', task.id]">{{ task.title }}</a> ({{ task.status }})</li>
      }
    </ul>
  `
})
export class TasksPage {
  // Filled by the route's resolver (withComponentInputBinding), on the server and again in the browser.
  readonly tasks = input.required<Task[]>();
}
