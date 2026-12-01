export type StorageKind = 'memory' | 'localStorage';

const storageKey = 'demo-access-token';
let memoryToken: string | null = null;

export function saveToken(kind: StorageKind, token: string): void {
  if (kind === 'localStorage') {
    window.localStorage.setItem(storageKey, token);
  } else {
    memoryToken = token;
  }
}

export function hasMemoryToken(): boolean {
  return memoryToken !== null;
}

export function clearTokens(): void {
  memoryToken = null;
  window.localStorage.removeItem(storageKey);
}

// Simulates what injected script can read from web storage without any help from your code.
export function attackerReadsStorage(): string[] {
  const found: string[] = [];
  for (const store of [window.localStorage, window.sessionStorage]) {
    for (let index = 0; index < store.length; index += 1) {
      const key = store.key(index);
      if (key) found.push(`${key}=${store.getItem(key) ?? ''}`);
    }
  }
  return found;
}
