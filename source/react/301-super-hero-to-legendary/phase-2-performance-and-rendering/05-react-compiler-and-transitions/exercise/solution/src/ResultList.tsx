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
  const visible = [...items]
    .sort((a, b) => a.label.localeCompare(b.label))
    .filter((item) => item.label.toLowerCase().includes(needle));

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
