import { readFile } from 'node:fs/promises';

const pkg = JSON.parse(await readFile(new URL('../package.json', import.meta.url), 'utf8'));

// Exact versions only: 1.2.3 or 1.2.3-beta.1. Ranges, tags, URLs and paths are rejected.
const exact = /^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$/;
const problems = [];
let count = 0;

for (const group of ['dependencies', 'devDependencies', 'optionalDependencies']) {
  for (const [name, range] of Object.entries(pkg[group] ?? {})) {
    count += 1;
    if (!exact.test(range)) {
      problems.push(`${group}.${name}: "${range}" is not an exact version`);
    }
  }
}

if (problems.length > 0) {
  console.error(`Dependency policy failed:\n- ${problems.join('\n- ')}`);
  process.exitCode = 1;
} else {
  console.log(`ok: ${count} dependencies are pinned to exact versions`);
}
