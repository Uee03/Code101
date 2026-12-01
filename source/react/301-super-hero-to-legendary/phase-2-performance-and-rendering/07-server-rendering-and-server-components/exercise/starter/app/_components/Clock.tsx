'use client';

export function Clock() {
  // TODO 1: the server and the browser print different times, so hydration can fail.
  // Show the time only after hydration (state set in an effect) and print a placeholder first.
  return <p>Browser time: {new Date().toLocaleTimeString()}</p>;
}
