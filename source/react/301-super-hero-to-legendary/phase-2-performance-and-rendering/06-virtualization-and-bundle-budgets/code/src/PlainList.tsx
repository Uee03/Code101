import type { Row } from './data';

type PlainListProps = { rows: Row[] };

export function PlainList({ rows }: PlainListProps) {
  return (
    <>
      <p>
        Rows in the page: {rows.length} of {rows.length}
      </p>
      <div className="scroller" tabIndex={0} role="list" aria-label="Tasks (all rows)">
        {rows.map((row) => (
          <div key={row.id} role="listitem" className="row" style={{ height: 36 }}>
            {row.title} <span className="status">{row.status}</span>
          </div>
        ))}
      </div>
    </>
  );
}
