import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

// TODO 1: add 'notes' to this list so the new slice is protected too.
const features = ['tasks', 'teams'];

const deepImport = {
  group: ['@/features/*/*'],
  message: 'Import a feature only through its index.ts. Inside a feature use relative paths.',
};
const noApp = { group: ['@/App'], message: 'Lower layers must not import the app layer.' };

function otherFeatures(name) {
  return features
    .filter((feature) => feature !== name)
    .flatMap((feature) => [`@/features/${feature}`, `@/features/${feature}/*`]);
}

function restrict(...patterns) {
  return { 'no-restricted-imports': ['error', { patterns }] };
}

export default defineConfig([
  globalIgnores(['dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  {
    files: ['src/**/*.{ts,tsx}'],
    languageOptions: { globals: globals.browser },
    rules: restrict(deepImport),
  },
  {
    files: ['src/shared/**/*.{ts,tsx}'],
    rules: restrict(deepImport, noApp, {
      group: ['@/features', '@/features/*'],
      message: 'Shared code must not depend on features.',
    }),
  },
  ...features.map((name) => ({
    files: [`src/features/${name}/**/*.{ts,tsx}`],
    rules: restrict(deepImport, noApp, {
      group: otherFeatures(name),
      message: 'Features must not import each other. Compose them in src/App.tsx.',
    }),
  })),
]);
