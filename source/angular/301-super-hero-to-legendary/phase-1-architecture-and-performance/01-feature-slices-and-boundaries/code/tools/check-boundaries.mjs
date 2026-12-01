// An architecture test without a test framework: read every import, apply tools/boundaries.json.
import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join, relative, resolve, sep } from 'node:path';

const root = process.cwd();
const config = JSON.parse(readFileSync(join(root, 'tools', 'boundaries.json'), 'utf8'));
const srcDir = join(root, 'src');
const libsDir = join(srcDir, 'libs');

function listTypeScript(dir) {
  const found = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      found.push(...listTypeScript(full));
    } else if (entry.name.endsWith('.ts')) {
      found.push(full);
    }
  }
  return found;
}

// The alias "@tasks/domain" lives in the folder src/libs/tasks/domain.
const libFolders = Object.keys(config.libs).map((alias) => ({
  alias,
  folder: join(libsDir, ...alias.slice(1).split('/'))
}));

function libOf(path) {
  const hit = libFolders.find(({ folder }) => path.startsWith(folder + sep));
  return hit ? hit.alias : 'app';
}

const infoOf = (alias) => (alias === 'app' ? config.app : config.libs[alias]);

function ruleProblem(fromAlias, toAlias) {
  const from = infoOf(fromAlias);
  const to = infoOf(toAlias);
  if (fromAlias === toAlias) {
    return 'a library must not import itself through its alias';
  }
  if (!config.typeRules[from.type].includes(to.type)) {
    return `type "${from.type}" may not depend on type "${to.type}"`;
  }
  if (from.slice !== to.slice) {
    if (!config.sliceRules[from.slice].includes(to.slice)) {
      return `slice "${from.slice}" may not depend on slice "${to.slice}"`;
    }
    if (from.type !== 'app' && to.slice !== 'shared' && !config.crossSliceTypes.includes(to.type)) {
      return `another slice may only use the "${config.crossSliceTypes.join('", "')}" libraries of slice "${to.slice}"`;
    }
  }
  return null;
}

function problemFor(fromAlias, specifier, file) {
  if (specifier.startsWith('.')) {
    const targetAlias = libOf(resolve(dirname(file), specifier));
    return targetAlias === fromAlias ? null : `relative import reaches into ${targetAlias}; import its alias instead`;
  }
  if (config.libs[specifier]) {
    return ruleProblem(fromAlias, specifier);
  }
  const deep = Object.keys(config.libs).find((alias) => specifier.startsWith(`${alias}/`));
  return deep ? `deep import into ${deep}; import the public API (index.ts) only` : null;
}

const importPattern = /(?:import|export)\s[^'"`;]*?from\s*['"]([^'"]+)['"]|import\(\s*['"]([^'"]+)['"]\s*\)/g;
const files = listTypeScript(srcDir);
const violations = [];

for (const file of files) {
  const fromAlias = libOf(file);
  const text = readFileSync(file, 'utf8');
  for (const match of text.matchAll(importPattern)) {
    const specifier = match[1] ?? match[2];
    const problem = problemFor(fromAlias, specifier, file);
    if (problem) {
      violations.push(`${relative(root, file).split(sep).join('/')}: "${specifier}": ${problem}`);
    }
  }
}

if (violations.length > 0) {
  console.error(`${violations.length} boundary violation(s):`);
  for (const line of violations) {
    console.error(`  ${line}`);
  }
  process.exit(1);
}

console.log(`Checked ${files.length} files in ${libFolders.length} libraries: 0 violations.`);
