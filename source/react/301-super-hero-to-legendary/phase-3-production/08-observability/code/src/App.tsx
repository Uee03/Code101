import { useState } from 'react';
import { ErrorBoundary } from './ErrorBoundary';
import { tracedFetch } from './telemetry/trace';

function Bomb({ armed }: { armed: boolean }) {
  if (armed) throw new Error('Render failed on purpose');
  return <p>The widget is fine.</p>;
}

export default function App() {
  const [armed, setArmed] = useState(false);
  const [result, setResult] = useState('No request yet.');

  async function call(path: string) {
    const response = await tracedFetch(path);
    setResult(`${path} answered ${response.status}`);
  }

  return (
    <main>
      <h1>Observability lab</h1>
      <ErrorBoundary onReset={() => setArmed(false)}>
        <Bomb armed={armed} />
      </ErrorBoundary>
      <p className="buttons">
        <button type="button" onClick={() => setArmed(true)}>
          Throw while rendering
        </button>
        <button
          type="button"
          onClick={() => {
            throw new Error('Click handler failed on purpose');
          }}
        >
          Throw in a click handler
        </button>
        <button
          type="button"
          onClick={() => {
            void Promise.reject(new Error('Promise rejected on purpose'));
          }}
        >
          Reject a promise
        </button>
        <button type="button" onClick={() => void call('/api/ping')}>
          Call /api/ping
        </button>
        <button type="button" onClick={() => void call('/api/fail')}>
          Call /api/fail
        </button>
      </p>
      <p role="status">{result}</p>
    </main>
  );
}
