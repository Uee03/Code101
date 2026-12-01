import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { TasksApi } from '@tasks/data-access';
import { Task, nextStatus } from '@tasks/domain';
import { TaskCard } from '@tasks/ui';

@Component({
  selector: 'tasks-board',
  imports: [TaskCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (task of tasks(); track task.id) {
      <tasks-task-card [task]="task" (advance)="advance($event)" />
    } @empty {
      <p>No tasks yet.</p>
    }
  `
})
export class Board {
  private readonly api = inject(TasksApi);
  protected readonly tasks = signal<readonly Task[]>([]);

  constructor() {
    void this.api.list().then((tasks) => this.tasks.set(tasks));
  }

  protected async advance(id: string): Promise<void> {
    const current = this.tasks().find((task) => task.id === id);
    if (!current) {
      return;
    }
    const updated = await this.api.setStatus(id, nextStatus(current.status));
    this.tasks.update((list) => list.map((task) => (task.id === id ? updated : task)));
  }
}
