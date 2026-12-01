import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const origin = 'http://localhost:5174';
const hostOrigin = 'http://localhost:5173';

export default defineConfig({
  base: origin,
  plugins: [
    react({ reactRefreshHost: hostOrigin }),
    federation({
      name: 'tasksRemote',
      filename: 'remoteEntry.js',
      exposes: { './TaskWidget': './src/TaskWidget.tsx' },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: {
    host: 'localhost',
    port: 5174,
    strictPort: true,
    origin,
    cors: { origin: hostOrigin },
  },
  preview: { host: 'localhost', port: 5174, strictPort: true, cors: { origin: hostOrigin } },
  build: { target: 'chrome89' },
});
