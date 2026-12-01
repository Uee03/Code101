import { useState, type FormEvent } from 'react';
import '@code101/tokens/tokens.css';
import { Button, TextField } from '@code101/ui';

type Theme = 'system' | 'light' | 'dark';

const themes: Theme[] = ['system', 'light', 'dark'];

export default function App() {
  const [theme, setTheme] = useState<Theme>('system');
  const [title, setTitle] = useState('');
  const [tasks, setTasks] = useState<string[]>([]);
  const error = title.length > 40 ? 'Use at most 40 characters.' : undefined;

  function chooseTheme(next: Theme) {
    setTheme(next);
    if (next === 'system') {
      document.documentElement.removeAttribute('data-theme');
    } else {
      document.documentElement.dataset.theme = next;
    }
  }

  function addTask(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setTasks((current) => [...current, title.trim()]);
    setTitle('');
  }

  return (
    <main>
      <h1>Design system lab</h1>
      <fieldset className="theme-buttons">
        <legend>Theme</legend>
        {themes.map((name) => (
          <Button
            key={name}
            variant={theme === name ? 'primary' : 'secondary'}
            aria-pressed={theme === name}
            onClick={() => chooseTheme(name)}
          >
            {name}
          </Button>
        ))}
      </fieldset>
      <form onSubmit={addTask}>
        <TextField
          label="Task title"
          hint="At most 40 characters."
          error={error}
          value={title}
          onChange={(event) => setTitle(event.target.value)}
        />
        <Button type="submit" disabled={title.trim() === '' || error !== undefined}>
          Add task
        </Button>
      </form>
      <ul>
        {tasks.map((task, index) => (
          <li key={`${index}-${task}`}>{task}</li>
        ))}
      </ul>
    </main>
  );
}
