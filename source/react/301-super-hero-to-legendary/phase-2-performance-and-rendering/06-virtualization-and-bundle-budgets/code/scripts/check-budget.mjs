import { readFile } from 'node:fs/promises';
import { gzipSync } from 'node:zlib';

const budget = JSON.parse(await readFile(new URL('../budget.json', import.meta.url), 'utf8'));
const manifest = JSON.parse(
  await readFile(new URL('../dist/.vite/manifest.json', import.meta.url), 'utf8'),
);

async function gzipSize(file) {
  const bytes = await readFile(new URL(`../dist/${file}`, import.meta.url));
  return gzipSync(bytes).length;
}

const entryKey = Object.keys(manifest).find((key) => manifest[key].isEntry);
if (!entryKey) throw new Error('No entry chunk found in dist/.vite/manifest.json');

// The initial JavaScript is the entry chunk plus every chunk it imports statically.
function collectInitial(key, seen = new Set()) {
  if (seen.has(key)) return seen;
  seen.add(key);
  for (const next of manifest[key].imports ?? []) collectInitial(next, seen);
  return seen;
}

const problems = [];

let initialBytes = 0;
for (const key of collectInitial(entryKey)) {
  initialBytes += await gzipSize(manifest[key].file);
}
console.log(`initial JavaScript: ${initialBytes} bytes gzip (limit ${budget.initialJsGzipBytes})`);
if (initialBytes > budget.initialJsGzipBytes) problems.push('initial JavaScript is over budget');

for (const [key, chunk] of Object.entries(manifest)) {
  if (!chunk.isDynamicEntry) continue;
  const size = await gzipSize(chunk.file);
  console.log(`lazy chunk ${key}: ${size} bytes gzip (limit ${budget.lazyChunkGzipBytes})`);
  if (size > budget.lazyChunkGzipBytes) problems.push(`${key} is over the lazy chunk budget`);
}

for (const source of budget.mustBeLazy) {
  const found = Object.values(manifest).some(
    (chunk) => chunk.isDynamicEntry && chunk.src === source,
  );
  console.log(`${found ? 'ok' : 'MISSING'} lazy chunk for ${source}`);
  if (!found) problems.push(`${source} must be loaded with import()`);
}

if (problems.length > 0) {
  console.error(`Budget failed:\n- ${problems.join('\n- ')}`);
  process.exitCode = 1;
} else {
  console.log('Budget passed');
}
