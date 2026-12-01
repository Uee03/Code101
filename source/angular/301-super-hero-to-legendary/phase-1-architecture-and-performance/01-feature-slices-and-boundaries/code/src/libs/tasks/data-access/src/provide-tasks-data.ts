import { Provider } from '@angular/core';
import { InMemoryTasksApi } from './in-memory-tasks-api';
import { TasksApi } from './tasks-api';

export function provideTasksData(): Provider[] {
  return [{ provide: TasksApi, useClass: InMemoryTasksApi }];
}
