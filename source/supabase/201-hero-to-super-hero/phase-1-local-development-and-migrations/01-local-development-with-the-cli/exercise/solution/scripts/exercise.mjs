import { execFileSync } from 'node:child_process';

const output = execFileSync(
  'docker',
  ['ps', '--filter', 'name=supabase-201', '--format', '{{.Names}}'],
  { encoding: 'utf8' },
);

const names = output.split('\n').filter((line) => line.trim() !== '');

for (const name of names.sort()) {
  console.log(name);
}
console.log('Containers:', names.length);
