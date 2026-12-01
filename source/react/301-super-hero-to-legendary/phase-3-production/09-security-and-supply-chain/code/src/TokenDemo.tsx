import { useState } from 'react';
import {
  attackerReadsStorage,
  clearTokens,
  hasMemoryToken,
  saveToken,
  type StorageKind,
} from './tokenStore';

export function TokenDemo() {
  const [kind, setKind] = useState<StorageKind>('memory');
  const [message, setMessage] = useState('Nothing happened yet.');

  function signIn() {
    saveToken(kind, 'demo-token-not-a-real-secret');
    setMessage(`Signed in. The fake token is kept in: ${kind}.`);
  }

  function steal() {
    const found = attackerReadsStorage();
    setMessage(
      found.length === 0
        ? `The simulated attacker found nothing in web storage. Token in memory: ${hasMemoryToken() ? 'yes' : 'no'}.`
        : `The simulated attacker read: ${found.join(', ')}`,
    );
  }

  function signOut() {
    clearTokens();
    setMessage('Signed out. Every stored token was removed.');
  }

  return (
    <section aria-labelledby="token-heading">
      <h2 id="token-heading">Where does the token live?</h2>
      <label htmlFor="kind">Storage for the demo token</label>{' '}
      <select id="kind" value={kind} onChange={(event) => setKind(event.target.value as StorageKind)}>
        <option value="memory">Memory only</option>
        <option value="localStorage">localStorage</option>
      </select>
      <p className="buttons">
        <button type="button" onClick={signIn}>
          Sign in (demo)
        </button>
        <button type="button" onClick={steal}>
          Simulate script reading web storage
        </button>
        <button type="button" onClick={signOut}>
          Sign out
        </button>
      </p>
      <p role="status">{message}</p>
    </section>
  );
}
