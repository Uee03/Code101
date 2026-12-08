export type TaskStatus = 'todo' | 'in_progress' | 'done' | 'blocked';

export interface Task {
  readonly id: string;
  readonly teamId: string;
  readonly title: string;
  readonly status: TaskStatus;
}

export const STATUS_LABEL: Record<TaskStatus, string> = {
  todo: 'To do',
  in_progress: 'In progress',
  done: 'Done',
  blocked: 'Blocked'
};

// A blocked task is unblocked by a person, never advanced by the board.
export function nextStatus(status: TaskStatus): TaskStatus {
  switch (status) {
    case 'todo':
      return 'in_progress';
    case 'in_progress':
      return 'done';
    default:
      return status;
  }
}

export function countOpen(tasks: readonly Task[]): number {
  return tasks.filter((task) => task.status !== 'done').length;
}
