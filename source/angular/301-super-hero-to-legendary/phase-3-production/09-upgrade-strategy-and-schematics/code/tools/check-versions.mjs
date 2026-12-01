// Upgrade hygiene check: every Angular package in package.json must have the same exact version.
// Angular's CLI, build and compiler packages must match @angular/core; mixing versions causes confusing build errors.
import { readFileSync } from 'node:fs';

const manifest = JSON.parse(readFileSync('package.json', 'utf8'));
const versions = new Map();

for (const group of ['dependencies', 'devDependencies']) {
  for (const [name, version] of Object.entries(manifest[group] ?? {})) {
    if (name.startsWith('@angular/')) {
      versions.set(name, version);
    }
  }
}

const expected = versions.get('@angular/core');
const mismatches = [...versions].filter(([, version]) => version !== expected);

if (!expected || mismatches.length > 0) {
  console.error('Angular packages are not aligned:');
  for (const [name, version] of versions) {
    console.error(`  ${name} ${version}${version === expected ? '' : '  <-- differs from @angular/core'}`);
  }
  process.exit(1);
}

console.log(`Angular packages are aligned at ${expected} (${versions.size} packages).`);
