import { isDevMode } from '@angular/core';

const warned = new Set<string>();

// One console warning per deprecated feature, in development only: loud enough to be seen, quiet enough to be ignored in production.
export function deprecate(feature: string, advice: string): void {
  if (!isDevMode() || warned.has(feature)) {
    return;
  }
  warned.add(feature);
  console.warn(`[deprecated] ${feature}: ${advice}`);
}
