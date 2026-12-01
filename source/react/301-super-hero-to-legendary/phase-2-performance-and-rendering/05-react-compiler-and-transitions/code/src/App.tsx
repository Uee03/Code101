import { useState, useTransition, type ChangeEvent } from 'react';
import { makeItems } from './data';
import { ResultList } from './ResultList';

type Mode = 'transition' | 'urgent';

const items = makeItems(2000);

export default function App() {
  const [mode, setMode] = useState<Mode>('transition');
  const [text, setText] = useState('');
  const [query, setQuery] = useState('');
  const [clicks, setClicks] = useState(0);
  const [isPending, startTransition] = useTransition();

  function onChange(event: ChangeEvent<HTMLInputElement>) {
    const next = event.target.value;
    setText(next);
    if (mode === 'urgent') {
      setQuery(next);
    } else {
      startTransition(() => setQuery(next));
    }
  }

  return (
    <main>
      <h1>Compiler lab</h1>
      <fieldset>
        <legend>Update mode for the list</legend>
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'transition'}
            onChange={() => setMode('transition')}
          />{' '}
          Transition (low priority)
        </label>{' '}
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'urgent'}
            onChange={() => setMode('urgent')}
          />{' '}
          Urgent (same priority as typing)
        </label>
      </fieldset>
      <p>
        <label htmlFor="filter">Filter</label> <input id="filter" value={text} onChange={onChange} />
      </p>
      <p>
        <button type="button" onClick={() => setClicks(clicks + 1)}>
          Clicks: {clicks}
        </button>{' '}
        <span>{isPending ? 'Updating the list...' : 'List is up to date'}</span>
      </p>
      <ResultList items={items} query={query} />
    </main>
  );
}
