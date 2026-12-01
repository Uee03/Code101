import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Comments } from './comments';
import { Task } from './task';

@Component({
  selector: 'app-task-detail',
  imports: [Comments],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>{{ task().title }}</h1>
    <p>Status: {{ task().status }}</p>

    @defer (hydrate on interaction) {
      <app-comments />
    } @placeholder {
      <p>Comments</p>
    }
  `
})
export class TaskDetail {
  readonly task = input.required<Task>();
}
