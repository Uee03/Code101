import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Panel } from '@shared/ui';
import { TasksApi } from '@tasks/data-access';
import { Task, countOpen } from '@tasks/domain';
import { TEAMS } from '@teams/domain';

@Component({
  selector: 'teams-team-list',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (row of rows(); track row.id) {
      <shared-panel [heading]="row.name">
        <p>Open tasks: {{ row.open }}</p>
      </shared-panel>
    }
  `
})
export class TeamList {
  // TODO 1: run "npm run check:boundaries" and read the violation for the TasksApi import.
  // TODO 2: delete the TasksApi import, the "inject" and "signal" imports, the "api" field, the "tasks" signal and the constructor.
  // TODO 3: add "readonly tasks = input.required<readonly Task[]>();" (and import "input") so the route's resolver can supply the tasks.
  private readonly api = inject(TasksApi);
  protected readonly tasks = signal<readonly Task[]>([]);

  constructor() {
    void this.api.list().then((tasks) => this.tasks.set(tasks));
  }

  protected readonly rows = computed(() =>
    TEAMS.map((team) => ({
      id: team.id,
      name: team.name,
      open: countOpen(this.tasks().filter((task) => task.teamId === team.id))
    }))
  );
}
