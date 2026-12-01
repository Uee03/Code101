import 'server-only';

export type Task = { id: number; title: string };

type Store = { tasks: Task[]; nextId: number };

// Kept on globalThis so the development server's hot reload does not reset the data.
const holder = globalThis as typeof globalThis & { __taskStore?: Store };
const store: Store = (holder.__taskStore ??= {
  tasks: [
    { id: 1, title: 'Read the Server Components documentation' },
    { id: 2, title: 'Check the audit log' },
  ],
  nextId: 3,
});

export async function listTasks(): Promise<Task[]> {
  return [...store.tasks];
}

export async function countTasks(): Promise<number> {
  return store.tasks.length;
}

export async function insertTask(title: string): Promise<Task> {
  const task = { id: store.nextId, title };
  store.nextId += 1;
  store.tasks.push(task);
  return task;
}
