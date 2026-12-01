import { readdir, readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { extraRules } from './extra-rules.mjs';

const has = (pattern) => (line) => pattern.test(line);

const upgradeRules = [
  {
    id: 'react19-render',
    severity: 'error',
    set: 'upgrade',
    message: 'ReactDOM.render and ReactDOM.hydrate were removed in React 19: use createRoot or hydrateRoot',
    test: has(/\bReactDOM\.(render|hydrate)\(/),
  },
  {
    id: 'react19-default-props',
    severity: 'error',
    set: 'upgrade',
    message: 'defaultProps on function components was removed: use default parameter values',
    test: has(/\.defaultProps\s*=/),
  },
  {
    id: 'react19-prop-types',
    severity: 'error',
    set: 'upgrade',
    message: 'propTypes are ignored in React 19: use TypeScript types',
    test: has(/from ['"]prop-types['"]|\.propTypes\s*=/),
  },
  {
    id: 'react19-find-dom-node',
    severity: 'error',
    set: 'upgrade',
    message: 'findDOMNode was removed: use a ref',
    test: has(/\bfindDOMNode\(/),
  },
  {
    id: 'react19-string-ref',
    severity: 'error',
    set: 'upgrade',
    message: 'String refs were removed: use a ref object or a callback ref',
    test: has(/\bref=["']/),
  },
  {
    id: 'react19-test-utils',
    severity: 'error',
    set: 'upgrade',
    message: "act moved: import { act } from 'react' (the other test-utils functions were removed)",
    test: has(/from ['"]react-dom\/test-utils['"]/),
  },
  {
    id: 'react19-forward-ref',
    severity: 'info',
    set: 'upgrade',
    message: 'ref is a normal prop in React 19: forwardRef still works, plan to remove it',
    test: has(/\bforwardRef\(/),
  },
];

const reviewRules = [
  {
    id: 'L01-deep-import',
    severity: 'error',
    set: 'review',
    message: 'Import a feature only through its index.ts (lesson 01)',
    test: has(/from ['"]@\/features\/[^/'"]+\/[^'"]+['"]/),
  },
  {
    id: 'L01-cross-feature',
    severity: 'error',
    set: 'review',
    message: 'Features must not import each other (lesson 01)',
    test: (line, file) => {
      const imported = /from ['"]@\/features\/([^/'"]+)/.exec(line)?.[1];
      const owner = /(?:^|\/)features\/([^/]+)\//.exec(file)?.[1];
      return Boolean(imported && owner && imported !== owner);
    },
  },
  {
    id: 'L03-clickable-div',
    severity: 'error',
    set: 'review',
    message: 'A div with onClick is not keyboard accessible: use a button (lesson 03)',
    test: has(/<div[^>]*\bonClick=/),
  },
  {
    id: 'L03-img-alt',
    severity: 'error',
    set: 'review',
    message: 'An img needs an alt attribute, empty if decorative (lesson 03)',
    test: has(/<img\b(?![^>]*\balt=)[^>]*>/),
  },
  {
    id: 'L08-swallowed-error',
    severity: 'warn',
    set: 'review',
    message: 'An empty catch hides errors: report or handle them (lesson 08)',
    test: has(/catch\s*(\([^)]*\))?\s*\{\s*\}/),
  },
  {
    id: 'L09-raw-html',
    severity: 'error',
    set: 'review',
    message: 'dangerouslySetInnerHTML without a sanitizer in the file (lesson 09)',
    unlessFile: /sanitize/i,
    test: has(/dangerouslySetInnerHTML/),
  },
  {
    id: 'L09-token-storage',
    severity: 'error',
    set: 'review',
    message: 'A token in web storage can be read by any injected script (lesson 09)',
    test: has(/(localStorage|sessionStorage)\.setItem\(\s*['"][^'"]*(token|jwt|secret)[^'"]*['"]/i),
  },
  {
    id: 'L09-token-in-url',
    severity: 'error',
    set: 'review',
    message: 'A token in a URL ends up in history and logs (lesson 09)',
    test: has(/[?&](access_)?token=/),
  },
  {
    id: 'L09-secret-in-env',
    severity: 'error',
    set: 'review',
    message: 'VITE_ variables are shipped to every visitor: no secrets (lesson 09)',
    test: has(/VITE_[A-Z0-9_]*(SECRET|PRIVATE|PASSWORD|API_KEY|TOKEN)/),
  },
  {
    id: 'L09-unsafe-inline',
    severity: 'error',
    set: 'review',
    message: "A CSP with 'unsafe-inline' or 'unsafe-eval' weakens script protection (lesson 09)",
    test: has(/'unsafe-inline'|"unsafe-inline"|unsafe-eval/),
  },
  {
    id: 'L09-unpinned-dependency',
    severity: 'error',
    set: 'review',
    message: 'Dependencies must be exact versions (lesson 09)',
    files: /(^|\/)package\.json$/,
    test: has(/^\s*"[^"]+":\s*"(?:[\^~*]|latest)/),
  },
];

const args = process.argv.slice(2);
const folder = args[0];
const optionAt = args.indexOf('--rules');
const selected = optionAt === -1 ? 'all' : args[optionAt + 1];

if (!folder || !['upgrade', 'review', 'all'].includes(selected)) {
  console.error('Usage: node scripts/scan.mjs <folder> [--rules upgrade|review|all]');
  process.exit(2);
}

const rules = [...upgradeRules, ...reviewRules, ...extraRules].filter(
  (rule) => selected === 'all' || rule.set === selected,
);
const extensions = new Set(['.js', '.jsx', '.ts', '.tsx', '.mjs', '.json']);
const names = (await readdir(folder, { recursive: true }))
  .map((name) => name.replaceAll('\\', '/'))
  .filter((name) => extensions.has(extname(name)) && !name.includes('node_modules/'))
  .sort();

const findings = [];
for (const name of names) {
  const text = await readFile(join(folder, name), 'utf8');
  const lines = text.split(/\r?\n/);
  lines.forEach((line, index) => {
    for (const rule of rules) {
      if (rule.files && !rule.files.test(name)) continue;
      if (rule.unlessFile && rule.unlessFile.test(text)) continue;
      if (rule.test(line, name)) findings.push({ name, line: index + 1, rule });
    }
  });
}

const counts = {};
for (const finding of findings) {
  const { id, severity, message } = finding.rule;
  console.log(`${finding.name}:${finding.line} [${severity}] ${id}: ${message}`);
  counts[severity] = (counts[severity] ?? 0) + 1;
}

if (findings.length === 0) {
  console.log('No findings.');
} else {
  const files = new Set(findings.map((finding) => finding.name));
  const parts = ['error', 'warn', 'info'].filter((level) => counts[level]).map((level) => `${level}: ${counts[level]}`);
  console.log(`${findings.length} findings in ${files.size} files (${parts.join(', ')})`);
}
process.exitCode = counts.error ? 1 : 0;
