// A release gate: automated checks for controls taught in Angular 301. Passing is necessary, never sufficient:
// the human review in docs/release-review.md covers what a script cannot see.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const readJson = (file) => JSON.parse(readFileSync(file, 'utf8'));
const readText = (file) => (existsSync(file) ? readFileSync(file, 'utf8') : '');

function listFiles(dir) {
  const found = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      found.push(...listFiles(full));
    } else {
      found.push(full);
    }
  }
  return found;
}

const manifest = readJson('package.json');
const workspace = existsSync('angular.json') ? readJson('angular.json') : {};
const indexHtml = readText(join('src', 'index.html'));
const sources = listFiles('src')
  .filter((file) => file.endsWith('.ts'))
  .map((path) => ({ path: path.split('\\').join('/'), text: readFileSync(path, 'utf8') }));
const build = Object.values(workspace.projects ?? {})[0]?.architect?.build ?? {};
const production = build.configurations?.production ?? {};
const dependencies = ['dependencies', 'devDependencies', 'optionalDependencies'].flatMap((group) =>
  Object.entries(manifest[group] ?? {})
);

const pass = (detail) => ({ status: 'PASS', detail });
const fail = (detail) => ({ status: 'FAIL', detail });
const skip = (detail) => ({ status: 'SKIP', detail });
const filesMatching = (pattern) => sources.filter(({ text }) => pattern.test(text)).map(({ path }) => path);

// [id, lesson number, check]
const checks = [
  ['pinned-deps', '08', () => {
    const loose = dependencies.filter(([, range]) => !/^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/.test(range));
    return loose.length === 0
      ? pass(`${dependencies.length} dependencies are exact versions`)
      : fail(`not exact: ${loose.map(([name]) => name).join(', ')}`);
  }],
  ['lockfile', '08', () =>
    existsSync('package-lock.json') ? pass('package-lock.json is present') : fail('package-lock.json is missing')],
  ['angular-aligned', '09', () => {
    const angular = dependencies.filter(([name]) => name.startsWith('@angular/'));
    const versions = new Set(angular.map(([, version]) => version));
    return versions.size === 1 ? pass(`${[...versions][0]} (${angular.length} packages)`) : fail(`found ${[...versions].join(', ')}`);
  }],
  ['no-zonejs', '03', () => {
    const polyfills = JSON.stringify(build.options?.polyfills ?? []);
    return manifest.dependencies?.['zone.js'] || polyfills.includes('zone.js')
      ? fail('zone.js is still part of the build')
      : pass('zoneless build');
  }],
  ['budgets', '03', () =>
    (production.budgets ?? []).some((budget) => budget.type === 'initial' && budget.maximumError)
      ? pass('initial budget has an error limit')
      : fail('no initial budget with maximumError')],
  ['hidden-source-maps', '07', () => {
    const maps = production.sourceMap;
    return maps === undefined || maps === false || maps.hidden === true
      ? pass('production maps are off or hidden')
      : fail('production source maps are public');
  }],
  ['csp-nonce', '08', () =>
    indexHtml.includes('ngCspNonce=') ? pass('index.html carries ngCspNonce') : fail('index.html has no ngCspNonce attribute')],
  ['no-inline-critical', '08', () =>
    production.optimization?.styles?.inlineCritical === false
      ? pass('critical CSS is not inlined (no inline script)')
      : fail('set optimization.styles.inlineCritical to false')],
  ['language-and-title', '05', () =>
    /<html[^>]*\slang="[a-z]/i.test(indexHtml) && /<title>[^<]+<\/title>/i.test(indexHtml)
      ? pass('lang and title are set')
      : fail('index.html needs a lang attribute and a title')],
  ['error-handler', '07', () =>
    sources.some(({ text }) => /provide:\s*ErrorHandler/.test(text))
      ? pass('a custom ErrorHandler is provided')
      : fail('no ErrorHandler provider found')],
  ['no-bypass', '08', () => {
    const hits = filesMatching(/bypassSecurityTrust/);
    return hits.length === 0 ? pass('no bypassSecurityTrust calls') : fail(`bypassSecurityTrust in ${hits.join(', ')}`);
  }],
  ['no-token-storage', '08', () => {
    const hits = filesMatching(/(?:local|session)Storage\.setItem\(\s*['"`][^'"`]*(?:token|jwt|secret|password)/i);
    return hits.length === 0 ? pass('no token written to web storage') : fail(`token in web storage: ${hits.join(', ')}`);
  }],
  ['ssr-allowed-hosts', '04', () => {
    if (!build.options?.ssr) {
      return skip('not a server-rendered app');
    }
    const hosts = build.options?.security?.allowedHosts ?? [];
    return hosts.length > 0 ? pass(`${hosts.length} allowed host(s)`) : fail('security.allowedHosts is empty');
  }]
];

let passed = 0;
let failed = 0;
let skipped = 0;
for (const [id, lesson, run] of checks) {
  const { status, detail } = run();
  if (status === 'PASS') {
    passed += 1;
  } else if (status === 'FAIL') {
    failed += 1;
  } else {
    skipped += 1;
  }
  console.log(`${status}  ${id.padEnd(20)} L${lesson}  ${detail}`);
}

console.log(`Release gate: ${passed} passed, ${failed} failed, ${skipped} skipped.`);
process.exit(failed > 0 ? 1 : 0);
