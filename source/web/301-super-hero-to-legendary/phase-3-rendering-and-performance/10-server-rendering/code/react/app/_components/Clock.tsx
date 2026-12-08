'use client';

import { useEffect, useState } from 'react';

export function Clock() {
  const [now, setNow] = useState<string | null>(null);

  // The time is only known in the browser, so it is set after hydration.
  useEffect(() => {
    setNow(new Date().toLocaleTimeString());
  }, []);

  return <p>Browser time: {now ?? 'loading...'}</p>;
}
