import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  build: { manifest: true },
  server: { host: 'localhost', port: 5173, strictPort: true },
});
