import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [
    react(),
    federation({
      name: 'shellHost',
      remotes: {
        tasksRemote: {
          type: 'module',
          name: 'tasksRemote',
          entry: 'http://localhost:5174/remoteEntry.js',
        },
      },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true, origin: 'http://localhost:5173' },
  build: { target: 'chrome89' },
});
