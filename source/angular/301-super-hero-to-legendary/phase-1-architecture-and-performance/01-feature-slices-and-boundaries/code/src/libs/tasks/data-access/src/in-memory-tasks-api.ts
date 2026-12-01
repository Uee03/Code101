import { Injectable } from '@angular/core';
import { Task, TaskStatus } from '@tasks/domain';
import { TasksApi } from './tasks-api';

const SEED: readonly Task[] = [
  { id: 't1', teamId: 'platform', title: 'Write the OpenAPI file', status: 'done' },
  { id: 't2', teamId: 'platform', title: 'Seed the database', status: 'in_progress' },
  { id: 't3', teamId: 'web', title: 'Build the board', status: 'todo' },
  { id: 't4', teamId: 'web', title: 'Fix focus after navigation', status: 'blocked' }
];

@Injectable()
export class InMemoryTasksApi extends TasksApi {
  private tasks: readonly Task[] = SEED;

  override async list(): Promise<readonly Task[]> {
    return this.tasks;
  }

  override async setStatus(id: string, status: TaskStatus): Promise<Task> {
    const current = this.tasks.find((task) => task.id === id);
    if (!current) {
      throw new Error(`Unknown task ${id}`);
    }
    const updated: Task = { ...current, status };
    this.tasks = this.tasks.map((task) => (task.id === id ? updated : task));
    return updated;
  }
}
