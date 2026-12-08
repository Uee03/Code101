import { connection } from 'next/server';
import { Suspense } from 'react';
import { listTasks } from '@/lib/store';
import { AddTaskForm } from './_components/AddTaskForm';
import { Clock } from './_components/Clock';
import { Stats } from './_components/Stats';

export default async function Page() {
  await connection();
  const tasks = await listTasks();

  return (
    <main>
      <h1>SSR lab</h1>
      <p>This text was rendered on the server at {new Date().toISOString()}.</p>
      <h2>Tasks</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>{task.title}</li>
        ))}
      </ul>
      <AddTaskForm />
      <Clock />
      <Suspense fallback={<p>Loading stats...</p>}>
        <Stats />
      </Suspense>
    </main>
  );
}
