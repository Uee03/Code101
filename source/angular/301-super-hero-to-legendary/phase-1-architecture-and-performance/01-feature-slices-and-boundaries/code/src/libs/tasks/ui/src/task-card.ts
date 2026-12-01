import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Panel } from '@shared/ui';
import { STATUS_LABEL, Task } from '@tasks/domain';

@Component({
  selector: 'tasks-task-card',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <shared-panel [heading]="task().title">
      <p>Status: {{ label() }}</p>
      <button type="button" (click)="advance.emit(task().id)" [attr.aria-label]="'Advance ' + task().title">
        Advance
      </button>
    </shared-panel>
  `
})
export class TaskCard {
  readonly task = input.required<Task>();
  readonly advance = output<string>();

  protected readonly label = computed(() => STATUS_LABEL[this.task().status]);
}
