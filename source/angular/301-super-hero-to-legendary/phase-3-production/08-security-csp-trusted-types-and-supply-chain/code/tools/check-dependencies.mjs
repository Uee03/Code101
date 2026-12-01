// A dependency policy check without extra tools: every dependency pinned to an exact version, a committed lockfile,
// save-exact in .npmrc, and no install-time scripts of our own.
import { existsSync, readFileSync } from 'node:fs';

const manifest = JSON.parse(readFileSync('package.json', 'utf8'));
const npmrc = existsSync('.npmrc') ? readFileSync('.npmrc', 'utf8') : '';
const exactVersion = /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/;
const problems = [];
let count = 0;

for (const group of ['dependencies', 'devDependencies', 'optionalDependencies']) {
  for (const [name, range] of Object.entries(manifest[group] ?? {})) {
    count += 1;
    if (!exactVersion.test(range)) {
      problems.push(`${group}.${name}: "${range}" is not an exact version (ranges, tags, git and file sources are not allowed)`);
    }
  }
}

if (!/^save-exact\s*=\s*true$/m.test(npmrc)) {
  problems.push('.npmrc must contain save-exact=true');
}
if (!existsSync('package-lock.json')) {
  problems.push('package-lock.json is missing: run "npm install" once and commit the file');
}
for (const script of ['preinstall', 'install', 'postinstall']) {
  if (manifest.scripts?.[script]) {
    problems.push(`scripts.${script} runs code at install time: remove it or review it as a security change`);
  }
}

if (problems.length > 0) {
  console.error(`${problems.length} dependency policy problem(s):`);
  for (const problem of problems) {
    console.error(`  ${problem}`);
  }
  process.exit(1);
}

console.log(`Checked ${count} dependencies: all pinned, lockfile present.`);
