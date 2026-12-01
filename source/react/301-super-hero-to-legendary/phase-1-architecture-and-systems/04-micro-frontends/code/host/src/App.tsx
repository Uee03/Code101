import { lazy, Suspense, useState } from 'react';
import { RemoteBoundary } from './RemoteBoundary';

const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      <RemoteBoundary name="tasks">
        <Suspense fallback={<p>Loading tasks...</p>}>
          <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
        </Suspense>
      </RemoteBoundary>
    </main>
  );
}
