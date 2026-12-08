export const STATUSES = ['todo', 'in_progress', 'done', 'blocked'] as const;

export type Status = (typeof STATUSES)[number];

export interface Task {
  readonly id: number;
  readonly title: string;
  readonly status: Status;
}

// Deterministic demo data: the same count always gives the same list.
export function makeTasks(count: number): Task[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    title: `Task ${index + 1}`,
    status: STATUSES[index % STATUSES.length]
  }));
}
