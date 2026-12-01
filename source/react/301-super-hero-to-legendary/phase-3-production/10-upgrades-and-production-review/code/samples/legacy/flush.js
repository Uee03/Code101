import { act } from 'react-dom/test-utils';

export function flush() {
  return act(async () => {});
}
