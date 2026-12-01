export type Task = { id: string; teamId: string; title: string; done: boolean };

export const seedTasks: Task[] = [
  { id: 't1', teamId: 'platform', title: 'Upgrade the build image', done: false },
  { id: 't2', teamId: 'platform', title: 'Rotate the signing key', done: true },
  { id: 't3', teamId: 'growth', title: 'Review the sign-up funnel', done: false },
];
