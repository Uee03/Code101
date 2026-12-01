// A tiny local collector for the lesson: it prints each Core Web Vitals report as one JSON line.
import { createServer } from 'node:http';

const port = 4318;
const maxBytes = 8 * 1024;

const server = createServer((request, response) => {
  if (request.method !== 'POST' || request.url !== '/telemetry/vitals') {
    response.writeHead(404).end();
    return;
  }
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
      const metric = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      // JSON.stringify escapes newlines, so a client cannot forge extra log lines.
      console.log(JSON.stringify({ name: metric.name, value: metric.value, rating: metric.rating, path: metric.path }));
      response.writeHead(204).end();
    } catch {
      response.writeHead(400).end();
    }
  });
});

server.listen(port, 'localhost', () => {
  console.log(`Vitals collector on http://localhost:${port}`);
});
