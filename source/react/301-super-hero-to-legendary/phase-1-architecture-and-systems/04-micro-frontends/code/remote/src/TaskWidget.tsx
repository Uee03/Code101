import { useEffect, useState } from 'react';
import './task-widget.css';

export type TaskWidgetProps = {
  teamName: string;
  onCountChange?: (openCount: number) => void;
};

type Task = { id: number; title: string; done: boolean };

const initialTasks: Task[] = [
  { id: 1, title: 'Review the release plan', done: false },
  { id: 2, title: 'Update the runbook', done: false },
  { id: 3, title: 'Close last sprint', done: true },
];

export default function TaskWidget({ teamName, onCountChange }: TaskWidgetProps) {
  const [tasks, setTasks] = useState(initialTasks);
  const openCount = tasks.filter((task) => !task.done).length;

  useEffect(() => {
    onCountChange?.(openCount);
  }, [onCountChange, openCount]);

  function toggle(id: number) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return (
    <section className="tasks-widget" aria-label={`Tasks of ${teamName}`}>
      <h2>Tasks of {teamName}</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
    </section>
  );
}
