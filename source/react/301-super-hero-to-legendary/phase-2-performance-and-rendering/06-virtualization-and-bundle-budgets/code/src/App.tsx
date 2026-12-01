import { lazy, Suspense, useState } from 'react';
import { makeRows } from './data';
import { PlainList } from './PlainList';
import { VirtualList } from './VirtualList';

const ReportPanel = lazy(() => import('./ReportPanel'));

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
      {showReport ? (
        <Suspense fallback={<p>Loading the report...</p>}>
          <ReportPanel rows={rows} />
        </Suspense>
      ) : null}
    </main>
  );
}
