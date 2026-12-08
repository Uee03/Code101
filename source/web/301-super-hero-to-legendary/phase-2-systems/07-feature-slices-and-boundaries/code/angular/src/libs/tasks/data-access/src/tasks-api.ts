import { Task, TaskStatus } from '@tasks/domain';

// The port: features depend on this class, never on a concrete implementation.
export abstract class TasksApi {
  abstract list(): Promise<readonly Task[]>;
  abstract setStatus(id: string, status: TaskStatus): Promise<Task>;
}
