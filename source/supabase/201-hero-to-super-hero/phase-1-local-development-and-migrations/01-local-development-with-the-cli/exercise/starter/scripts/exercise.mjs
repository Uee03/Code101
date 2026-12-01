import { execFileSync } from 'node:child_process';

const output = execFileSync(
  'docker',
  ['ps', '--filter', 'name=supabase-201', '--format', '{{.Names}}'],
  { encoding: 'utf8' },
);

const names = output.split('\n').filter((line) => line.trim() !== '');

// TODO 1: sort `names` alphabetically (names.sort()) and print one name per line.

// TODO 2: print "Containers: " followed by how many names there are.
