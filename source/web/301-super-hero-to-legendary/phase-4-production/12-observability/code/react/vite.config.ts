import type { IncomingMessage, ServerResponse } from 'node:http';
import react from '@vitejs/plugin-react';
import { defineConfig, type Connect, type Plugin } from 'vite';

const maxBody = 10_000;

// Receives telemetry events and prints one line per event. A stand-in for a real collector.
function collect(request: IncomingMessage, response: ServerResponse): void {
  if (request.method !== 'POST') {
    response.statusCode = 405;
    response.end();
    return;
  }
  const chunks: Buffer[] = [];
  let size = 0;
  request.on('data', (chunk: Buffer) => {
    size += chunk.length;
    if (size <= maxBody) chunks.push(chunk);
  });
  request.on('end', () => {
    if (size > maxBody) {
      response.statusCode = 413;
      response.end();
      return;
    }
    try {
      // Parsing and printing again keeps one event on one line, whatever the client sent.
      const event: unknown = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      console.log(`[telemetry] ${JSON.stringify(event)}`);
      response.statusCode = 204;
    } catch {
      response.statusCode = 400;
    }
    response.end();
  });
}

function ping(request: IncomingMessage, response: ServerResponse): void {
  const header = request.headers.traceparent;
  console.log(`[api] /api/ping traceparent=${JSON.stringify(header ?? 'none')}`);
  setTimeout(() => {
    response.setHeader('content-type', 'application/json');
    response.end(JSON.stringify({ ok: true }));
  }, 150);
}

function fail(request: IncomingMessage, response: ServerResponse): void {
  const header = request.headers.traceparent;
  console.log(`[api] /api/fail traceparent=${JSON.stringify(header ?? 'none')}`);
  response.statusCode = 500;
  response.end();
}

function register(middlewares: Connect.Server): void {
  middlewares.use('/telemetry', collect);
  middlewares.use('/api/ping', ping);
  middlewares.use('/api/fail', fail);
}

function demoBackend(): Plugin {
  return {
    name: 'demo-backend',
    configureServer(server) {
      register(server.middlewares);
    },
    configurePreviewServer(server) {
      register(server.middlewares);
    },
  };
}

export default defineConfig({
  plugins: [react(), demoBackend()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
