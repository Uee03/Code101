import { useTasks } from './useTasks';

type TaskListProps = { teamId: string; teamName: string };

export function TaskList({ teamId, teamName }: TaskListProps) {
  const { visible, toggle } = useTasks(teamId);

  return (
    <section aria-label={`Tasks of ${teamName}`}>
      <ul>
        {visible.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
      <p>
        {visible.length} tasks for {teamName}
      </p>
    </section>
  );
}
