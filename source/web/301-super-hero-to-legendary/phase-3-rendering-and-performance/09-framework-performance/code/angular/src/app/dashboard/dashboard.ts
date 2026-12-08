import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { STATUSES, Status, makeTasks } from '../data/make-tasks';
import { StatusChart } from './status-chart';

@Component({
  selector: 'app-dashboard',
  imports: [StatusChart],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class Dashboard {
  protected readonly statuses = STATUSES;
  protected readonly tasks = signal(makeTasks(2000));
  protected readonly filter = signal<Status | 'all'>('all');

  protected readonly visible = computed(() => {
    const filter = this.filter();
    return filter === 'all' ? this.tasks() : this.tasks().filter((task) => task.status === filter);
  });

  protected readonly counts = computed(() => {
    const counts: Record<Status, number> = { todo: 0, in_progress: 0, done: 0, blocked: 0 };
    for (const task of this.tasks()) {
      counts[task.status] += 1;
    }
    return counts;
  });

  protected select(value: string): void {
    const match = this.statuses.find((status) => status === value);
    this.filter.set(match ?? 'all');
  }
}
