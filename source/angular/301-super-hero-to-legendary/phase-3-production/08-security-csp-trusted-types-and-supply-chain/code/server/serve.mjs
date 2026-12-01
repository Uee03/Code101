// A production-like static server for the built app: per-request CSP nonce and security headers.
// For the lesson only. In production the same headers are set by your reverse proxy, CDN edge function or SSR server.
import { randomBytes } from 'node:crypto';
import { createReadStream, existsSync, readFileSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, resolve, sep } from 'node:path';

const root = resolve('dist', 'tasks-app', 'browser');
const port = Number(process.env.PORT ?? 8080);
const indexTemplate = readFileSync(resolve(root, 'index.html'), 'utf8');

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript',
  '.css': 'text/css',
  '.json': 'application/json',
  '.svg': 'image/svg+xml',
  '.txt': 'text/plain'
};

const baseHeaders = {
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
  'Cross-Origin-Opener-Policy': 'same-origin'
};

function policy(nonce) {
  return [
    "default-src 'self'",
    "script-src 'self'",
    `style-src 'self' 'nonce-${nonce}'`,
    "img-src 'self' data:",
    "connect-src 'self' http://localhost:8000",
    "base-uri 'self'",
    "object-src 'none'",
    "form-action 'self'",
    "frame-ancestors 'none'",
    "require-trusted-types-for 'script'",
    'trusted-types angular angular#bundler'
  ].join('; ');
}

function serveFile(pathname, request, response) {
  let decoded;
  try {
    decoded = decodeURIComponent(pathname);
  } catch {
    response.writeHead(400, baseHeaders).end();
    return;
  }
  const file = resolve(root, `.${decoded}`);
  const type = types[extname(file)];
  if (!file.startsWith(root + sep) || !type || !existsSync(file) || !statSync(file).isFile()) {
    response.writeHead(404, baseHeaders).end();
    return;
  }
  response.writeHead(200, { ...baseHeaders, 'Content-Type': type, 'Cache-Control': 'public, max-age=31536000, immutable' });
  if (request.method === 'HEAD') {
    response.end();
    return;
  }
  createReadStream(file).pipe(response);
}

createServer((request, response) => {
  if (request.method !== 'GET' && request.method !== 'HEAD') {
    response.writeHead(405, { ...baseHeaders, Allow: 'GET, HEAD' }).end();
    return;
  }
  const { pathname } = new URL(request.url ?? '/', 'http://localhost');
  if (pathname === '/' || pathname === '/index.html') {
    // A new, unpredictable nonce for every response, so the HTML must never be cached.
    const nonce = randomBytes(16).toString('base64');
    response.writeHead(200, {
      ...baseHeaders,
      'Content-Type': types['.html'],
      'Content-Security-Policy': policy(nonce),
      'Cache-Control': 'no-store'
    });
    response.end(request.method === 'HEAD' ? undefined : indexTemplate.replaceAll('__CSP_NONCE__', nonce));
    return;
  }
  serveFile(pathname, request, response);
}).listen(port, 'localhost', () => {
  console.log(`Production-like server on http://localhost:${port}`);
});
