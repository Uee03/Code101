import { useEffect } from 'react';
import { AnnouncerProvider } from './a11y/Announcer';
import { TaskPanel } from './TaskPanel';

export default function App() {
  useEffect(() => {
    let stop: (() => void) | undefined;
    let cancelled = false;
    if (import.meta.env.DEV) {
      void import('./a11y/audit').then((module) => {
        if (!cancelled) stop = module.startAudit();
      });
    }
    return () => {
      cancelled = true;
      stop?.();
    };
  }, []);

  return (
    <AnnouncerProvider>
      <a className="skip-link" href="#main">
        Skip to main content
      </a>
      <header>
        <p className="brand">Accessibility lab</p>
      </header>
      <main id="main" tabIndex={-1}>
        <h1>Accessibility at scale</h1>
        <TaskPanel />
      </main>
      <footer>
        <p>Teaching example, no real data.</p>
      </footer>
    </AnnouncerProvider>
  );
}
