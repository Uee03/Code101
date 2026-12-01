import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Panel } from '@shared/ui';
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
  // Bound from the route's resolver (withComponentInputBinding). This slice never calls the tasks API itself.
  readonly tasks = input.required<readonly Task[]>();

  protected readonly rows = computed(() =>
    TEAMS.map((team) => ({
      id: team.id,
      name: team.name,
      open: countOpen(this.tasks().filter((task) => task.teamId === team.id))
    }))
  );
}
