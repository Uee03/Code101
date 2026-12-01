import babel from '@rolldown/plugin-babel';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// `--mode nocompiler` builds the same code without React Compiler, so you can compare.
export default defineConfig(({ mode }) => ({
  plugins: [
    react(),
    ...(mode === 'nocompiler' ? [] : [babel({ presets: [reactCompilerPreset()] })]),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true },
}));
