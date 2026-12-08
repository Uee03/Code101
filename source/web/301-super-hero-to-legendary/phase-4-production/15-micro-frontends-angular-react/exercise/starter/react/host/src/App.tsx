import { lazy, useState } from 'react';

// TODO 1: import RemoteBoundary from './RemoteBoundary' and Suspense from 'react'.
const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      {/* TODO 2: wrap the widget in RemoteBoundary (name "tasks") and in Suspense with a loading text. */}
      <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
    </main>
  );
}
