import { readFile } from 'node:fs/promises';

const tokens = JSON.parse(await readFile(new URL('./tokens.json', import.meta.url), 'utf8'));

function channel(value) {
  const c = value / 255;
  return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
}

function luminance(hex) {
  const n = Number.parseInt(hex.slice(1), 16);
  return 0.2126 * channel((n >> 16) & 255) + 0.7152 * channel((n >> 8) & 255) + 0.0722 * channel(n & 255);
}

function ratio(a, b) {
  const [high, low] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (high + 0.05) / (low + 0.05);
}

// [foreground token, background token, minimum ratio]: 4.5 for text, 3 for borders and focus rings.
const pairs = [
  ['text', 'surface', 4.5],
  ['muted', 'surface', 4.5],
  ['primary', 'surface', 4.5],
  ['on-primary', 'primary', 4.5],
  ['danger', 'surface', 4.5],
  ['warning', 'surface', 4.5],
  ['border', 'surface', 3],
  ['focus', 'surface', 3],
];

let failed = false;
for (const mode of ['light', 'dark']) {
  for (const [foreground, background, minimum] of pairs) {
    const value = ratio(tokens.color[foreground][mode], tokens.color[background][mode]);
    const ok = value >= minimum;
    if (!ok) failed = true;
    console.log(`${ok ? 'PASS' : 'FAIL'} ${mode} ${foreground} on ${background}: ${value.toFixed(2)} (needs ${minimum})`);
  }
}
process.exitCode = failed ? 1 : 0;
