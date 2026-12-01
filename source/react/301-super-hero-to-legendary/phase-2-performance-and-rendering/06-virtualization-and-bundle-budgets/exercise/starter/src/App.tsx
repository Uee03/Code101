import { useState } from 'react';
import { makeRows } from './data';
import { PlainList } from './PlainList';
// TODO 1: this static import puts the report in the first download. Remove it.
import ReportPanel from './ReportPanel';
import { VirtualList } from './VirtualList';

const rows = makeRows(20000);

export default function App() {
  const [virtualized, setVirtualized] = useState(true);
  const [showReport, setShowReport] = useState(false);

  return (
    <main>
      <h1>Budget lab</h1>
      <p>
        <label>
          <input
            type="checkbox"
            checked={virtualized}
            onChange={(event) => setVirtualized(event.target.checked)}
          />{' '}
          Virtualize the list
        </label>
      </p>
      {virtualized ? <VirtualList rows={rows} /> : <PlainList rows={rows} />}
      <p>
        <button type="button" onClick={() => setShowReport(!showReport)}>
          {showReport ? 'Hide report' : 'Show report'}
        </button>
      </p>
      {/* TODO 2: load ReportPanel with lazy() and show a Suspense fallback while it loads. */}
      {showReport ? <ReportPanel rows={rows} /> : null}
    </main>
  );
}
