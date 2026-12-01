import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { Announcer } from '../a11y/announcer';
import { DsDialog } from '../a11y/dialog';

interface Task {
  readonly id: number;
  readonly title: string;
}

@Component({
  selector: 'app-tasks',
  imports: [DsDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 #title tabindex="-1">Tasks</h1>
    <p>{{ tasks().length }} tasks</p>
    <ul>
      @for (task of tasks(); track task.id) {
        <li>
          {{ task.title }}
          <button type="button" (click)="ask(task, confirm)">
            Delete<span class="visually-hidden"> {{ task.title }}</span>
          </button>
        </li>
      } @empty {
        <li>Nothing left to do.</li>
      }
    </ul>

    <ds-dialog #confirm heading="Delete this task?" (closed)="pending.set(null)">
      <p>"{{ pending()?.title }}" will be removed.</p>
      <button type="button" autofocus (click)="confirm.close()">Cancel</button>
      <button type="button" (click)="remove(confirm)">Delete</button>
    </ds-dialog>
  `
})
export class Tasks {
  private readonly announcer = inject(Announcer);
  private readonly injector = inject(Injector);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  protected readonly tasks = signal<Task[]>([
    { id: 1, title: 'Write the OpenAPI file' },
    { id: 2, title: 'Seed the database' },
    { id: 3, title: 'Build the board' }
  ]);
  protected readonly pending = signal<Task | null>(null);

  protected ask(task: Task, dialog: DsDialog): void {
    this.pending.set(task);
    dialog.open();
  }

  protected remove(dialog: DsDialog): void {
    const task = this.pending();
    if (!task) {
      return;
    }
    dialog.close();
    this.tasks.update((list) => list.filter((candidate) => candidate.id !== task.id));
    this.announcer.announce(`Deleted ${task.title}`);
    // The button that opened the dialog is gone, so the browser has nowhere to return focus to: put it somewhere meaningful.
    afterNextRender(() => this.title().nativeElement.focus(), { injector: this.injector });
  }
}
