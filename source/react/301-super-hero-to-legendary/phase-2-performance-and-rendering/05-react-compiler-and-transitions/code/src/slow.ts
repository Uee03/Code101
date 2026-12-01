// Teaching device: makes a row artificially slow. Real cost depends on your computer.
export function burn(milliseconds: number): void {
  const start = performance.now();
  while (performance.now() - start < milliseconds) {
    // wait
  }
}
