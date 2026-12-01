import { useVirtualizer } from '@tanstack/react-virtual';
import { useRef } from 'react';
import type { Row } from './data';

type VirtualListProps = { rows: Row[] };

const rowHeight = 36;

export function VirtualList({ rows }: VirtualListProps) {
  const scrollRef = useRef<HTMLDivElement>(null);
  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => scrollRef.current,
    estimateSize: () => rowHeight,
    overscan: 8,
  });
  const items = virtualizer.getVirtualItems();

  return (
    <>
      <p>
        Rows in the page: {items.length} of {rows.length}
      </p>
      <div
        ref={scrollRef}
        className="scroller"
        tabIndex={0}
        role="list"
        aria-label="Tasks (virtualized)"
      >
        <div style={{ height: virtualizer.getTotalSize(), position: 'relative' }}>
          {items.map((item) => {
            const row = rows[item.index];
            if (!row) return null;
            return (
              <div
                key={item.key}
                role="listitem"
                aria-posinset={item.index + 1}
                aria-setsize={rows.length}
                className="row"
                style={{
                  position: 'absolute',
                  top: 0,
                  left: 0,
                  width: '100%',
                  height: item.size,
                  transform: `translateY(${item.start}px)`,
                }}
              >
                {row.title} <span className="status">{row.status}</span>
              </div>
            );
          })}
        </div>
      </div>
    </>
  );
}
