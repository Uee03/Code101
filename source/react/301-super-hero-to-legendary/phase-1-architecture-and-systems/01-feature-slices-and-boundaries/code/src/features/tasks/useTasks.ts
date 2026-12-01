import { useState } from 'react';
import { seedTasks, type Task } from './model';

export function useTasks(teamId: string) {
  const [tasks, setTasks] = useState<Task[]>(seedTasks);
  const visible = tasks.filter((task) => task.teamId === teamId);

  function toggle(id: string) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return { visible, toggle };
}
