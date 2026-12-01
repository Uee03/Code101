// A tiny local collector and fake API for the lesson. It prints one JSON line per request it understands.
import { createServer } from 'node:http';

const port = 4318;
const maxBytes = 64 * 1024;

function summarise(path, data) {
  if (path === '/telemetry/errors') {
    return { kind: 'error', name: data.name, message: data.message, fingerprint: data.fingerprint, path: data.path };
  }
  if (path === '/telemetry/logs') {
    return { kind: 'log', level: data.level, message: data.message, fields: data.fields };
  }
  const spans = data.resourceSpans?.[0]?.scopeSpans?.[0]?.spans ?? [];
  return {
    kind: 'trace',
    spans: spans.map((span) => ({ name: span.name, traceId: span.traceId, status: span.status?.code }))
  };
}

function receive(request, response, path) {
  const chunks = [];
  let size = 0;
  request.on('data', (chunk) => {
    size += chunk.length;
    if (size > maxBytes) {
      response.writeHead(413).end();
      request.destroy();
      return;
    }
    chunks.push(chunk);
  });
  request.on('end', () => {
    try {
      const data = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      // JSON.stringify escapes newlines, so a client cannot forge extra log lines.
      console.log(JSON.stringify(summarise(path, data)));
      response.writeHead(204).end();
    } catch {
      response.writeHead(400).end();
    }
  });
}

function api(request, response, path) {
  console.log(JSON.stringify({ kind: 'api', path, traceparent: request.headers['traceparent'] ?? null }));
  const send = (status, body) => {
    response.writeHead(status, { 'Content-Type': 'application/json' }).end(JSON.stringify(body));
  };
  if (path === '/api/tasks') {
    send(200, [{ id: 1, title: 'Write the OpenAPI file' }, { id: 2, title: 'Seed the database' }]);
  } else if (path === '/api/slow') {
    setTimeout(() => send(200, { ok: true }), 1200);
  } else if (path === '/api/fail') {
    send(500, { title: 'Simulated failure' });
  } else {
    send(404, { title: 'Not found' });
  }
}

const receivers = new Set(['/telemetry/errors', '/telemetry/logs', '/telemetry/v1/traces']);

createServer((request, response) => {
  const { pathname } = new URL(request.url ?? '/', 'http://localhost');
  if (request.method === 'POST' && receivers.has(pathname)) {
    receive(request, response, pathname);
  } else if (request.method === 'GET' && pathname.startsWith('/api/')) {
    api(request, response, pathname);
  } else {
    response.writeHead(404).end();
  }
}).listen(port, 'localhost', () => {
  console.log(`Collector and fake API on http://localhost:${port}`);
});
