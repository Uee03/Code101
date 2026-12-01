import { useEffect } from 'react';
import type { Item } from './data';
import { burn } from './slow';

type ResultListProps = { items: Item[]; query: string };

function Row({ label }: { label: string }) {
  burn(0.2);
  return <li>{label}</li>;
}

export function ResultList({ items, query }: ResultListProps) {
  const needle = query.trim().toLowerCase();
  // TODO 1: sort() changes the array it is called on, and `items` belongs to the parent.
  // Run `npm run lint`, read the message, then fix it without changing the output.
  items.sort((a, b) => a.label.localeCompare(b.label));
  const visible = items.filter((item) => item.label.toLowerCase().includes(needle));

  useEffect(() => {
    console.info(`ResultList committed: ${visible.length} rows for "${query}"`);
  });

  return (
    <ul className="results">
      {visible.map((item) => (
        <Row key={item.id} label={item.label} />
      ))}
    </ul>
  );
}
