import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { installGlobalHandlers, installWebVitals, reportError } from './telemetry/install';
import './styles.css';

installGlobalHandlers();
installWebVitals();

createRoot(document.getElementById('root')!, {
  onCaughtError: (error, info) => reportError('react.caught', error, info.componentStack),
  onUncaughtError: (error, info) => reportError('react.uncaught', error, info.componentStack),
  onRecoverableError: (error, info) => reportError('react.recoverable', error, info.componentStack),
}).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
