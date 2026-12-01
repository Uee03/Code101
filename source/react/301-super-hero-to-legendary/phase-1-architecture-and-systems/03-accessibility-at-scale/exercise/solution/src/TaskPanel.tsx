import { useRef, useState, type FormEvent } from 'react';
import { useAnnounce } from './a11y/Announcer';

type Task = { id: number; title: string };

export function TaskPanel() {
  const announce = useAnnounce();
  const headingRef = useRef<HTMLHeadingElement>(null);
  const [tasks, setTasks] = useState<Task[]>([
    { id: 1, title: 'Write the release notes' },
    { id: 2, title: 'Book the review meeting' },
  ]);
  const [title, setTitle] = useState('');
  const [nextId, setNextId] = useState(3);

  function add(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const clean = title.trim();
    if (clean === '') return;
    setTasks((current) => [...current, { id: nextId, title: clean }]);
    setNextId(nextId + 1);
    setTitle('');
    announce(`Task added: ${clean}`);
  }

  function remove(task: Task) {
    setTasks((current) => current.filter((candidate) => candidate.id !== task.id));
    announce(`Task removed: ${task.title}`);
    headingRef.current?.focus();
  }

  return (
    <section aria-labelledby="tasks-heading">
      <h2 id="tasks-heading" tabIndex={-1} ref={headingRef}>
        Tasks
      </h2>
      <form onSubmit={add}>
        <label htmlFor="new-task">New task</label>{' '}
        <input id="new-task" value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
        <button type="submit">Add task</button>
      </form>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            {task.title}{' '}
            <button type="button" aria-label={`Remove ${task.title}`} onClick={() => remove(task)}>
              <span aria-hidden="true">×</span>
            </button>
          </li>
        ))}
      </ul>
      <button type="button" onClick={() => announce('Help is not written yet')}>
        Help
      </button>
    </section>
  );
}
